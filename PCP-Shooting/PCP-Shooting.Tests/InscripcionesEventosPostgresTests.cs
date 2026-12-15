using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;
namespace PCP_Shooting.Tests;

public sealed class InscripcionesEventosPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionCupoPagoEInscripcionSonAtomicosYPrivados()
    {
        await using var db=fixture.CrearContext();Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        await db.Database.OpenConnectionAsync();async Task Sql(string sql){await using var c=db.Database.GetDbConnection().CreateCommand();c.CommandText=sql;await c.ExecuteNonQueryAsync();}
        var migracion=new InscripcionesEventosV1();foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.DownOperations,db.Model))await Sql(c.CommandText);foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.UpOperations,db.Model))await Sql(c.CommandText);
        var reloj=new RelojDisponibilidad(DateTimeOffset.UtcNow);var usuario=new PerfilUsuario {Id=Guid.NewGuid(),Nombre="Eventos PG",Rol=RolUsuario.Administrador};db.PerfilesUsuario.Add(usuario);
        var persona=new ClientePersona {Id=Guid.NewGuid(),UsuarioId=usuario.Id,NumeroCliente="926418357",Nacimiento=new(2000,1,1),CreadoEnUtc=reloj.Ahora.UtcDateTime};db.Add(persona);
        var e=new Evento {Id=Guid.NewGuid(),Slug="evento-pg",Titulo="Encuentro",Resumen="Programa",DescripcionMarkdown="Evento de prueba",InicioUtc=reloj.Ahora.AddDays(1).UtcDateTime,FinUtc=reloj.Ahora.AddDays(1).AddHours(1).UtcDateTime,Estado=EstadoEvento.Publicado,Version=Guid.NewGuid(),CreadoEnUtc=reloj.Ahora.UtcDateTime,ActualizadoEnUtc=reloj.Ahora.UtcDateTime};db.Add(e);await db.SaveChangesAsync();
        var opciones=Options.Create(new ClipSandboxOptions {Enabled=true,CheckoutEnabled=true,ApiKey="test_public",SecretKey="private-test"});var tx=new TransaccionesPersistence(db);var eventos=new InscripcionesEventosService(db,tx,reloj,opciones,new EphemeralDataProtectionProvider());
        var config=await eventos.ConfigurarAsync(usuario.Id,e.Id,new ConfigurarOperacionEvento {Cupo=1,PrecioPorPersona=100,EdadMinima=18,LimiteGrupo=1,ApartadoMinutos=5,InscripcionesAbiertas=true},default);
        var inscripcion=await eventos.CrearAsync(usuario.Id,e.Id,new CrearInscripcionEvento {IdOperacion=Guid.NewGuid(),VersionEvento=config.Version,ImporteEsperado=100,NumerosCliente=[persona.NumeroCliente]},default);
        var op=Guid.NewGuid();var remoto=Guid.NewGuid();var aprobado=false;var posts=0;
        using var handler=new MercadoPagoApiTests.PagoHandler {Responder=req=>{if(req.Method==HttpMethod.Post)posts++;return MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=100,currency="MXN",external_reference=op.ToString(),status=aprobado?"approved":"pending",status_detail=new {code=aprobado?"AP-PAI01":"PE-3DS01"},affiliation=new {merchant_name="PCP SANDBOX"}});}};
        var clients=new MercadoPagoApiTests.ClientesHttp(handler);var checkout=new ClipCheckoutService(db,tx,clients,opciones,new ClipSandboxService(clients,opciones),new EscriturasService(db,tx),reloj,eventos:eventos);
        await checkout.CrearAsync(usuario.Id,"inscripciones-eventos",inscripcion.Id,new CrearPagoClip {IdOperacion=op,CardToken=Guid.NewGuid().ToString(),Email="pg@example.test",Telefono="5555555555",ImporteEsperado=100,VersionInscripcion=inscripcion.Version},default);
        reloj.Ahora=reloj.Ahora.AddMinutes(6);Assert.Equal(0,(await eventos.ConsultarOperacionAsync(e.Id,true,default)).Disponibles);
        await Sql("CREATE FUNCTION fallo_pago_evento() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallo_pago_evento BEFORE UPDATE ON \"InscripcionesEventos\" FOR EACH ROW EXECUTE FUNCTION fallo_pago_evento();");
        aprobado=true;await Assert.ThrowsAsync<DbUpdateException>(()=>checkout.ConsultarAsync(usuario.Id,op,false,default));db.ChangeTracker.Clear();
        Assert.Null((await db.Set<InscripcionEvento>().SingleAsync()).PagoConfirmadoEnUtc);Assert.Equal(EstadoPago.Pendiente,(await db.Set<PagoEvento>().SingleAsync()).Estado);Assert.Null((await db.IntentosPagoClip.SingleAsync()).AplicadoEnUtc);
        await Sql("DROP TRIGGER fallo_pago_evento ON \"InscripcionesEventos\"; DROP FUNCTION fallo_pago_evento();");
        Assert.True((await checkout.ConsultarAsync(usuario.Id,op,false,default)).Aplicado);Assert.True((await checkout.ConsultarAsync(usuario.Id,op,false,default)).Aplicado);Assert.Equal(1,posts);
        Assert.Equal(EstadoPago.Confirmado,(await db.Set<PagoEvento>().AsNoTracking().SingleAsync()).Estado);
        Assert.Equal(6,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname=current_schema() AND c.relname IN ('OperacionesEventos','BloqueosEventos','InscripcionesEventos','ParticipantesEventos','PagosEventos','MovimientosEventos') AND c.relrowsecurity
              AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
        (await db.Set<InscripcionEvento>().SingleAsync()).Total=1;await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<Npgsql.PostgresException>(()=>Sql(migracion.DownOperations.OfType<SqlOperation>().First().Sql));
    }
}
