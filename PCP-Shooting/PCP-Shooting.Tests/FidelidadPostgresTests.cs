using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class FidelidadPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionRecalculoReciboJsonYRollbackDeAjusteCompleto()
    {
        using var app=new OperacionesFactory(fixture);using var admin=app.Cliente(OperacionesFactory.AdminId);using var cliente=app.Cliente(OperacionesFactory.ClienteId);
        await admin.GetAsync("/api/usuarios/yo");
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            await db.Database.ExecuteSqlRawAsync("DROP TABLE \"OperacionesFidelidad\",\"MovimientosFidelidad\",\"RecompensasFidelidad\",\"TarjetasFidelidad\",\"ConfiguracionFidelidad\"");
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new BaseFidelidad().UpOperations,db.Model))await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            var actuales=new LlegadasYFidelidad().UpOperations.Where(o=>o.GetType().GetProperty("Table")?.GetValue(o) is string tabla && new[]{"ConfiguracionFidelidad","TarjetasFidelidad","MovimientosFidelidad","RecompensasFidelidad","OperacionesFidelidad"}.Contains(tabla)).ToArray();
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(actuales,db.Model))await db.Database.ExecuteSqlRawAsync(cmd.CommandText);

            Assert.Equal(5,await db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname=current_schema() AND c.relname IN ('ConfiguracionFidelidad','TarjetasFidelidad','MovimientosFidelidad','RecompensasFidelidad','OperacionesFidelidad')
                    AND c.relrowsecurity AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
                """).SingleAsync());
        }
        var cfg=await Leer(await admin.PutAsJsonAsync(FidelidadTests.Config,new{activa=true,visitasRequeridas=10,recompensa="Inicial",version=1}));
        var ruta=FidelidadTests.Cliente(OperacionesFactory.ClienteId);var primera=new{idOperacion=Guid.NewGuid(),cambio=8,motivo="Visitas históricas"};
        await Leer(await admin.PostAsJsonAsync(ruta+"/ajustes",primera));
        await using(var db=fixture.CrearContext())await db.Database.ExecuteSqlRawAsync("""
            CREATE FUNCTION pcp_fallo_fidelidad_prueba() RETURNS trigger LANGUAGE plpgsql AS $fn$
            BEGIN RAISE EXCEPTION 'Fallo simulado' USING ERRCODE='23505';END $fn$;
            CREATE TRIGGER pcp_fallo_fidelidad_prueba BEFORE INSERT ON "OperacionesFidelidad" FOR EACH ROW EXECUTE FUNCTION pcp_fallo_fidelidad_prueba();
            """);
        var segunda=new{idOperacion=Guid.NewGuid(),cambio=2,motivo="Otra corrección"};
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta+"/ajustes",segunda)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(8,(await db.Set<TarjetaFidelidad>().SingleAsync()).Sellos);Assert.Empty(await db.Set<RecompensaFidelidad>().ToListAsync());Assert.Single(await db.Set<MovimientoFidelidad>().ToListAsync());Assert.Single(await db.Set<OperacionFidelidad>().ToListAsync());
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER pcp_fallo_fidelidad_prueba ON \"OperacionesFidelidad\";DROP FUNCTION pcp_fallo_fidelidad_prueba()");
        }
        await Leer(await admin.PutAsJsonAsync(FidelidadTests.Config,new{activa=true,visitasRequeridas=5,recompensa="Reducida",version=cfg.GetProperty("version").GetInt64()}));
        var card=await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/yo");Assert.Equal(3,card.GetProperty("sellos").GetInt32());Assert.Equal(1,card.GetProperty("recompensasPendientes").GetInt32());
        await Leer(await admin.PostAsJsonAsync(ruta+"/ajustes",segunda));card=await Leer(await admin.PostAsJsonAsync(ruta+"/ajustes",segunda));Assert.Equal(0,card.GetProperty("sellos").GetInt32());Assert.Equal(2,card.GetProperty("recompensasPendientes").GetInt32());
        card=await Leer(await admin.PostAsJsonAsync(ruta+"/ajustes",primera));Assert.Equal(8,card.GetProperty("sellos").GetInt32());Assert.Equal(10,card.GetProperty("visitasRequeridas").GetInt32());
        var canje=await admin.PostAsJsonAsync(ruta+"/canjes",new{idOperacion=Guid.NewGuid()});Assert.Equal(HttpStatusCode.Conflict,canje.StatusCode);Assert.Contains("QR",await canje.Content.ReadAsStringAsync());
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(0,(await db.Set<TarjetaFidelidad>().SingleAsync()).Sellos);Assert.Equal(2,await db.Set<RecompensaFidelidad>().CountAsync());
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.Entidad==nameof(RecompensaFidelidad) && e.ActorId==OperacionesFactory.AdminId));
            Assert.Empty(await db.Set<MovimientoFidelidad>().Where(m=>m.Tipo==TipoMovimientoFidelidad.Sello || m.Tipo==TipoMovimientoFidelidad.Canje).ToListAsync());
            Assert.Equal(5,await db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname='public' AND c.relname IN ('ConfiguracionFidelidad','TarjetasFidelidad','MovimientosFidelidad','RecompensasFidelidad','OperacionesFidelidad')
                    AND c.relrowsecurity AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
                """).SingleAsync());
        }
    }
    private static async Task<JsonElement> Leer(HttpResponseMessage r){Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return await r.Content.ReadFromJsonAsync<JsonElement>();}
}
