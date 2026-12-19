using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClientesPersonasPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionAsignaMatriculasPrivadasAExistentesYNuevosYAltaMenorEsAtomica()
    {
        using var app=new OperacionesFactory(fixture);using var admin=app.Cliente(OperacionesFactory.AdminId);using var cliente=app.Cliente(OperacionesFactory.ClienteId);using var otro=app.Cliente(OperacionesFactory.OtroId);
        await admin.GetAsync("/api/usuarios/yo");
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            var restaurar = await PostgresEscriturasFixture.DesvincularAsync(db, "OperacionesClientesPersonas", "ClientesPersonas");
            await db.Database.ExecuteSqlRawAsync("DROP TABLE \"OperacionesClientesPersonas\",\"ClientesPersonas\"");
            // El CHECK regex contiene {8}; ejecutar el SQL sin el formato compuesto de ExecuteSqlRaw.
            await db.Database.OpenConnectionAsync();
            foreach(var comando in db.GetService<IMigrationsSqlGenerator>().Generate(new ClientesPersonalesYMenores().UpOperations,db.Model))
            {
                await using var sql=db.Database.GetDbConnection().CreateCommand();sql.CommandText=comando.CommandText;await sql.ExecuteNonQueryAsync();
            }
            await db.Database.CloseConnectionAsync();
            await restaurar();
            var personas=await db.Set<ClientePersona>().AsNoTracking().ToListAsync();Assert.Equal(3,personas.Count);Assert.Equal(3,personas.Select(p=>p.NumeroCliente).Distinct().Count());Assert.All(personas,p=>{Assert.Matches("^[1-9][0-9]{8}$",p.NumeroCliente);Assert.Null(p.Nacimiento);Assert.Null(p.TutorUsuarioId);});
            Assert.Equal(2,await db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname=current_schema() AND c.relname IN ('ClientesPersonas','OperacionesClientesPersonas') AND c.relrowsecurity
                AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
                """).SingleAsync());
            Assert.Equal(3,await db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace
                WHERE n.nspname=current_schema() AND p.proname IN ('pcp_registrar_identidad_cliente','pcp_cliente_al_registrar_perfil','pcp_cliente_identidad_permanente')
                AND NOT has_function_privilege('anon',p.oid,'EXECUTE') AND NOT has_function_privilege('authenticated',p.oid,'EXECUTE')
                """).SingleAsync());
        }
        var antes=await cliente.GetFromJsonAsync<JsonElement>(ClientesPersonasTests.Ruta+"/yo");var matricula=antes.GetProperty("numeroCliente").GetString();Assert.Equal(JsonValueKind.Null,antes.GetProperty("nacimiento").ValueKind);
        await ClientesPersonasTests.Propio(cliente);
        Assert.Equal(HttpStatusCode.OK,(await cliente.PutAsJsonAsync("/api/perfiles/yo",new{nombre="Nombre actualizado",telefono="9981234567"})).StatusCode);
        var perfil=await cliente.GetFromJsonAsync<JsonElement>("/api/perfiles/yo");Assert.Equal(matricula,perfil.GetProperty("numeroCliente").GetString());Assert.Equal(antes.GetProperty("id").GetGuid(),perfil.GetProperty("clienteId").GetGuid());
        // Alta normal de cuenta por el flujo previo: el trigger crea identidad, sin exigir otro endpoint para numerarla.
        var nuevo=Guid.NewGuid();using var nuevaCuenta=app.Cliente(nuevo);
        var r=await nuevaCuenta.PutAsJsonAsync("/api/perfiles/yo",new{nombre="Registro nuevo",telefono="9981234568"});Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());var nueva=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Matches("^[1-9][0-9]{8}$",nueva.GetProperty("numeroCliente").GetString()!);Assert.NotEqual(matricula,nueva.GetProperty("numeroCliente").GetString());
        await using(var db=fixture.CrearContext())
        {
            var identidad=await db.Set<ClientePersona>().AsNoTracking().SingleAsync(p=>p.UsuarioId==OperacionesFactory.ClienteId);
            var error=await Assert.ThrowsAsync<PostgresException>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"ClientesPersonas\" SET \"NumeroCliente\"='111111111' WHERE \"Id\"={identidad.Id}"));Assert.Equal("CK_ClientePersona_Permanente",error.ConstraintName);
            var duplicado=new ClientePersona{Id=Guid.NewGuid(),NumeroCliente=identidad.NumeroCliente,TutorUsuarioId=OperacionesFactory.ClienteId,NombreMenor="Duplicado",Nacimiento=new(2020,1,1),CreadoEnUtc=DateTime.UtcNow};db.Add(duplicado);
            var fallo=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());Assert.Equal("IX_ClientesPersonas_NumeroCliente",Assert.IsType<PostgresException>(fallo.InnerException).ConstraintName);db.ChangeTracker.Clear();
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION pcp_fallo_cliente_prueba() RETURNS trigger LANGUAGE plpgsql AS $fn$
                BEGIN RAISE EXCEPTION 'Fallo simulado' USING ERRCODE='23505'; END $fn$;
                CREATE TRIGGER pcp_fallo_cliente_prueba BEFORE INSERT ON "OperacionesClientesPersonas" FOR EACH ROW EXECUTE FUNCTION pcp_fallo_cliente_prueba();
                """);
        }
        var datos=new{idOperacion=Guid.NewGuid(),nombre="Menor propio",nacimiento="2020-01-01"};
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync(ClientesPersonasTests.Ruta+"/yo/menores",datos)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(4,await db.Set<ClientePersona>().CountAsync());Assert.Empty(await db.Set<ClientePersona>().Where(p=>p.TutorUsuarioId!=null).ToListAsync());Assert.False(await db.Set<OperacionClientePersona>().AnyAsync(o=>o.Id==datos.idOperacion));
            Assert.False(await db.EventosAuditoria.AnyAsync(e=>e.Entidad==nameof(ClientePersona) && e.Campos.Contains("NombreMenor")));
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER pcp_fallo_cliente_prueba ON \"OperacionesClientesPersonas\";DROP FUNCTION pcp_fallo_cliente_prueba()");
        }
        r=await cliente.PostAsJsonAsync(ClientesPersonasTests.Ruta+"/yo/menores",datos);Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());var menor=await r.Content.ReadFromJsonAsync<JsonElement>();
        r=await cliente.PostAsJsonAsync(ClientesPersonasTests.Ruta+"/yo/menores",datos);Assert.Equal(menor.GetRawText(),(await r.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());
        var id=menor.GetProperty("id").GetGuid();Assert.Equal(HttpStatusCode.NotFound,(await otro.GetAsync(ClientesPersonasTests.Ruta+"/beneficiarios/"+menor.GetProperty("numeroCliente").GetString())).StatusCode);
        r=await cliente.PutAsJsonAsync(ClientesPersonasTests.Ruta+"/yo/menores/"+id,new{idOperacion=Guid.NewGuid(),version=menor.GetProperty("version").GetGuid(),nombre="Nombre menor corregido",datos.nacimiento,activo=true});Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());Assert.Equal(menor.GetProperty("numeroCliente").GetString(),(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("numeroCliente").GetString());
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(4,await db.PerfilesUsuario.CountAsync());Assert.Equal(5,await db.Set<ClientePersona>().CountAsync());Assert.False(await db.PerfilesUsuario.AnyAsync(p=>p.Id==id));
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.Entidad==nameof(ClientePersona) && e.ActorId==OperacionesFactory.ClienteId && e.EntidadId==id));Assert.Empty(await db.Set<MovimientoFidelidad>().ToListAsync());Assert.Empty(await db.ReservasWeb.ToListAsync());
        }
    }
}
