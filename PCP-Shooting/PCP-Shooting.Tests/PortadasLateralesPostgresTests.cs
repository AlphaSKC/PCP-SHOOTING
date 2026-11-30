using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class PortadasLateralesPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionConservaFondoYCargaAnteriorYLateralConVersionYAuditoria()
    {
        using var origen=new OperacionesFactory(fixture); var storage=new ContenidoImagenesApiTests.StorageSimulado();
        using var app=origen.WithWebHostBuilder(b=>b.ConfigureServices(s=>{s.RemoveAll<IImagenStorage>();s.AddSingleton<IImagenStorage>(storage);}));
        using var admin=app.CreateClient(new(){BaseAddress=new Uri("https://localhost")});
        admin.DefaultRequestHeaders.Add("X-Usuario-Prueba",OperacionesFactory.AdminId.ToString()); admin.DefaultRequestHeaders.Authorization=new("Bearer","prueba");
        var id=Guid.NewGuid(); var vieja=Guid.NewGuid();
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            db.Add(new PortadaPagina{Id=id,Pagina="tienda",Configurada=true,Activa=true,ImagenUrl="/img/fondo.webp",Version=Guid.NewGuid(),ActualizadoEnUtc=DateTime.UtcNow});
            db.Add(new CargaPortadaPagina{Id=vieja,PortadaId=id,CreadorId=OperacionesFactory.AdminId,Ruta="portadas/tienda/anterior.png",Sha256=new string('a',64),TipoContenido="image/png",Tamano=10,VersionDestino=Guid.NewGuid(),CreadaEnUtc=DateTime.UtcNow});
            await db.SaveChangesAsync(); db.ChangeTracker.Clear();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"PortadasPagina\" DROP COLUMN \"ImagenLateralUrl\"; ALTER TABLE \"CargasPortadaPagina\" DROP COLUMN \"EsLateral\"");
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new ImagenLateralPortadas().UpOperations,db.Model)) await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            Assert.Null((await db.Set<PortadaPagina>().SingleAsync(p=>p.Id==id)).ImagenLateralUrl);
            Assert.False((await db.Set<CargaPortadaPagina>().SingleAsync(c=>c.Id==vieja)).EsLateral);
        }
        var op=Guid.NewGuid(); storage.Fallar=true;
        Assert.Equal(HttpStatusCode.BadGateway,(await PortadasLateralesTests.Subir(admin,op)).StatusCode);
        var r=await PortadasLateralesTests.Subir(admin,op); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var resultado=await r.Content.ReadFromJsonAsync<JsonElement>(); var url=resultado.GetProperty("imagenLateralUrl").GetString();
        Assert.Equal(HttpStatusCode.OK,(await PortadasLateralesTests.Subir(admin,op)).StatusCode); Assert.Equal(2,storage.Intentos);
        Assert.Equal(HttpStatusCode.Conflict,(await PortadasLateralesTests.Subir(admin,op,lateral:false)).StatusCode);
        var p=Assert.Single((await admin.GetFromJsonAsync<JsonElement>(PortadasLateralesTests.Ruta)).EnumerateArray());
        Assert.Equal("/img/fondo.webp",p.GetProperty("imagenUrl").GetString()); Assert.True(p.GetProperty("activa").GetBoolean()); Assert.Equal(url,p.GetProperty("imagenLateralUrl").GetString());
        r=await admin.PutAsJsonAsync(PortadasLateralesTests.Ruta+"/tienda",new{activa=true,imagenUrl="/img/fondo.webp",imagenLateralUrl=(string?)null,version=p.GetProperty("version").GetGuid()});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode); Assert.Equal(HttpStatusCode.Conflict,(await PortadasLateralesTests.Subir(admin,op)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.Null((await db.Set<PortadaPagina>().SingleAsync(p=>p.Id==id)).ImagenLateralUrl);
            Assert.True((await db.Set<CargaPortadaPagina>().SingleAsync(c=>c.Id==op)).EsLateral);
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.EntidadId==id && e.ActorId==OperacionesFactory.AdminId && e.Campos.Contains("ImagenLateralUrl")));
        }
    }
    [PostgresFact]
    public async Task ProvisionRealMantieneCompatibilidadYControlPrivado()
    {
        await using var db=fixture.CrearContext();
        Assert.Equal(2,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM information_schema.columns WHERE table_schema='public'
            AND (table_name='PortadasPagina' AND column_name='ImagenLateralUrl' AND is_nullable='YES'
                OR table_name='CargasPortadaPagina' AND column_name='EsLateral' AND column_default='false')
            """).SingleAsync());
        Assert.Equal(2,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='public' AND c.relname IN ('PortadasPagina','CargasPortadaPagina') AND c.relrowsecurity
                AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
    }
}
