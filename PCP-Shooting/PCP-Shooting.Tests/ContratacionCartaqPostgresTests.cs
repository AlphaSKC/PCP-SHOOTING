using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ContratacionCartaqPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionYPagoSonAtomicosYLasTablasNoSonPublicas()
    {
        await using var db=fixture.CrearContext();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        await db.Database.OpenConnectionAsync();
        async Task Sql(string sql) { await using var c=db.Database.GetDbConnection().CreateCommand();c.CommandText=sql;await c.ExecuteNonQueryAsync(); }
        var migracion=new ActivacionPresencialCartaq();
        foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.DownOperations,db.Model))await Sql(c.CommandText);
        foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.UpOperations,db.Model))await Sql(c.CommandText);
        var usuario=new PerfilUsuario { Id=Guid.NewGuid(),Nombre="CARTAQ PG",Rol=PCP_Shooting.Domain.Interfaces.RolUsuario.Administrador };db.PerfilesUsuario.Add(usuario);
        var persona=new ClientePersona { Id=Guid.NewGuid(),NumeroCliente="926418357",UsuarioId=usuario.Id,Nacimiento=new(2000,1,1),CreadoEnUtc=DateTime.UtcNow };
        db.Add(persona);await db.SaveChangesAsync();
        var opciones=Options.Create(new ClipSandboxOptions { Enabled=true,CheckoutEnabled=true,ApiKey="test_public",SecretKey="private-test" });
        var tx=new TransaccionesPersistence(db);
        var cartaq=new ContratacionCartaqService(db,tx,TimeProvider.System,Options.Create(new ContratacionCartaqOptions {Habilitada=true}),opciones);
        var contrato=await cartaq.CrearAsync(usuario.Id,new CrearContratacionCartaq { IdOperacion=Guid.NewGuid(),ClientePersonaId=persona.Id,TipoEsperado=TipoContratacionCartaq.Alta,ImporteEsperado=12000 },false,default);
        contrato=await new OperacionCartaqService(db,tx,TimeProvider.System,opciones).AprobarAsync(usuario.Id,contrato.Id,new AprobarRevisionCartaq {Version=contrato.Version},default);
        var op=Guid.NewGuid();var remoto=Guid.NewGuid();var aprobado=false;
        using var handler=new MercadoPagoApiTests.PagoHandler { Responder=_=>MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=12000,currency="MXN",external_reference=op.ToString(),status=aprobado?"approved":"pending",status_detail=new {code=aprobado?"AP-PAI01":"PE-3DS01"},affiliation=new {merchant_name="PCP SANDBOX"},approved_at=aprobado?(DateTime?)DateTime.UtcNow:null }) };
        var clients=new MercadoPagoApiTests.ClientesHttp(handler);
        var checkout=new ClipCheckoutService(db,tx,clients,opciones,new ClipSandboxService(clients,opciones),new EscriturasService(db,tx),TimeProvider.System,cartaq:cartaq);
        await checkout.CrearAsync(usuario.Id,"cartaq",contrato.Id,new CrearPagoClip {IdOperacion=op,CardToken=Guid.NewGuid().ToString(),Email="pg@example.test",Telefono="5555555555",ImporteEsperado=12000,VersionCartaq=contrato.Version},default);
        await Sql("CREATE FUNCTION fallo_cartaq() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallo_cartaq BEFORE UPDATE ON \"ContratacionesCartaq\" FOR EACH ROW EXECUTE FUNCTION fallo_cartaq();");
        aprobado=true;
        await Assert.ThrowsAsync<DbUpdateException>(()=>checkout.ConsultarAsync(usuario.Id,op,false,default));db.ChangeTracker.Clear();
        Assert.Equal(EstadoPago.Pendiente,(await db.Set<PagoCartaq>().SingleAsync()).Estado);
        Assert.Null((await db.IntentosPagoClip.SingleAsync()).AplicadoEnUtc);
        await Sql("DROP TRIGGER fallo_cartaq ON \"ContratacionesCartaq\"; DROP FUNCTION fallo_cartaq();");
        var r=await checkout.ConsultarAsync(usuario.Id,op,false,default);Assert.True(r.Aplicado);
        Assert.Equal(EstadoPago.Confirmado,(await db.Set<PagoCartaq>().AsNoTracking().SingleAsync()).Estado);
        Assert.Equal(EstadoContratacionCartaq.Activada,(await db.Set<ContratacionCartaq>().AsNoTracking().SingleAsync()).Estado);
        Assert.Empty(await db.Membresias.ToListAsync());
        Assert.Equal(2,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname=current_schema() AND c.relname IN ('RegularizacionesCartaq','ConfiguracionCartaq') AND c.relrowsecurity
              AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
        await Assert.ThrowsAsync<Npgsql.PostgresException>(()=>Sql(migracion.DownOperations.OfType<SqlOperation>().First().Sql));
    }
}
