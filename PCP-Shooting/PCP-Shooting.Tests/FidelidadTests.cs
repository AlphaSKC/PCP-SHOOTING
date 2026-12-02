using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class FidelidadTests
{
    [Theory]
    [InlineData(0,"Corrección")]
    [InlineData(31,"Corrección")]
    [InlineData(-31,"Corrección")]
    [InlineData(1,"   ")]
    [InlineData(1,"ab")]
    public async Task AjusteValidaCambioYMotivoAntesDeEscribir(int cambio,string motivo)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("admin");
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync(Cliente(PerfilesFactory.ClienteId)+"/ajustes",new{idOperacion=Guid.NewGuid(),cambio,motivo})).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Empty(await db.Set<TarjetaFidelidad>().ToListAsync());
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("barra",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    public async Task ConfiguracionYAjustesSoloAdministrador(string? rol,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente(rol);if(rol=="barra")await RolBarraTests.AgregarBarra(app);
        Assert.Equal(esperado,(await c.GetAsync(Config)).StatusCode);
        Assert.Equal(esperado,(await c.PutAsJsonAsync(Config,new{activa=true,visitasRequeridas=10,recompensa="",version=1})).StatusCode);
        Assert.Equal(esperado,(await c.PostAsJsonAsync(Cliente(PerfilesFactory.ClienteId)+"/ajustes",new{idOperacion=Guid.NewGuid(),cambio=1,motivo="Corrección"})).StatusCode);
    }

    [Fact]
    public async Task LecturasNoCreanTarjetasNiExponenAutorAlClienteYRecepcionNoVeConfiguracion()
    {
        using var app=new ContenidoImagenesApiTests.App();using var cliente=app.Cliente("cliente");using var recepcion=app.Cliente("recepcion");
        var r=await cliente.GetAsync("/api/fidelidad/yo");Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.True(r.Headers.CacheControl?.NoStore);
        Assert.Equal(HttpStatusCode.OK,(await recepcion.GetAsync(Cliente(PerfilesFactory.ClienteId))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await recepcion.GetAsync(Cliente(Guid.NewGuid()))).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Empty(await db.Set<TarjetaFidelidad>().ToListAsync());Assert.Empty(await db.Set<MovimientoFidelidad>().ToListAsync());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(31)]
    public async Task ConfiguracionRechazaRango(int visitas)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("admin");Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsJsonAsync(Config,new{activa=true,visitasRequeridas=visitas,recompensa="",version=1})).StatusCode);
    }

    [Fact]
    public async Task HistorialLimitadoSinNegativosNiDuplicadosYConservaPremiosAlEditarTexto()
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("admin");using var usuario=app.Cliente("cliente");
        var r=await c.PutAsJsonAsync(Config,new{activa=true,visitasRequeridas=2,recompensa="Original",version=1});Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync(Config,new{activa=true,visitasRequeridas=2,recompensa="Otro",version=1})).StatusCode);
        var ruta=Cliente(PerfilesFactory.ClienteId);Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync(ruta+"/ajustes",new{idOperacion=Guid.NewGuid(),cambio=-1,motivo="Corrección"})).StatusCode);
        for(var i=0;i<21;i++)Assert.Equal(HttpStatusCode.OK,(await c.PostAsJsonAsync(ruta+"/ajustes",new{idOperacion=Guid.NewGuid(),cambio=1,motivo="Corrección histórica"})).StatusCode);
        var card=await usuario.GetFromJsonAsync<JsonElement>("/api/fidelidad/yo");Assert.Equal(20,card.GetProperty("historial").GetArrayLength());Assert.All(card.GetProperty("historial").EnumerateArray(),m=>Assert.Equal(JsonValueKind.Null,m.GetProperty("actorId").ValueKind));
        Assert.Equal(10,card.GetProperty("recompensasPendientes").GetInt32());
        r=await c.GetAsync(Config);var cfg=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK,(await c.PutAsJsonAsync(Config,new{activa=false,visitasRequeridas=2,recompensa="Nueva",version=cfg.GetProperty("version").GetInt64()})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync(ruta+"/ajustes",new{idOperacion=Guid.NewGuid(),cambio=1,motivo="Corrección"})).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.All(await db.Set<RecompensaFidelidad>().ToListAsync(),p=>Assert.Equal("Original",p.Descripcion));
    }

    internal const string Config="/api/administracion/fidelidad";
    internal static string Cliente(Guid id)=>Config+"/clientes/"+id;
    [Fact]
    public async Task ConfiguraAjustaRecalculaOchoDeDiezYNoCanjeaSinProximaLlegadaQr()
    {
        using var app=new ContenidoImagenesApiTests.App();using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");using var recepcion=app.Cliente("recepcion");
        var r=await admin.GetAsync(Config);Assert.Equal(HttpStatusCode.OK,r.StatusCode);var cfg=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(cfg.GetProperty("activa").GetBoolean());Assert.Equal(10,cfg.GetProperty("visitasRequeridas").GetInt32());
        r=await admin.PutAsJsonAsync(Config,new{activa=true,visitasRequeridas=10,recompensa="Premio inicial",version=cfg.GetProperty("version").GetInt64()});Assert.Equal(HttpStatusCode.OK,r.StatusCode);cfg=await r.Content.ReadFromJsonAsync<JsonElement>();
        var op=Guid.NewGuid();var datos=new{idOperacion=op,cambio=8,motivo="Visitas anteriores"};var ruta=Cliente(PerfilesFactory.ClienteId);
        r=await admin.PostAsJsonAsync(ruta+"/ajustes",datos);Assert.Equal(HttpStatusCode.OK,r.StatusCode);var tarjeta=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(8,tarjeta.GetProperty("sellos").GetInt32());
        r=await admin.PutAsJsonAsync(Config,new{activa=true,visitasRequeridas=5,recompensa="Premio reducido",version=cfg.GetProperty("version").GetInt64()});Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        tarjeta=await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/yo");Assert.Equal(3,tarjeta.GetProperty("sellos").GetInt32());Assert.Equal(1,tarjeta.GetProperty("recompensasPendientes").GetInt32());Assert.Equal(0,tarjeta.GetProperty("totalVisitas").GetInt64());
        r=await admin.PostAsJsonAsync(ruta+"/ajustes",datos);Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.Equal(8,(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sellos").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta+"/ajustes",new{idOperacion=op,cambio=7,motivo=datos.motivo})).StatusCode);
        r=await recepcion.PostAsJsonAsync(ruta+"/canjes",new{idOperacion=Guid.NewGuid()});Assert.Equal(HttpStatusCode.Conflict,r.StatusCode);Assert.Contains("QR",await r.Content.ReadAsStringAsync());
        tarjeta=await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/yo");Assert.Equal(1,tarjeta.GetProperty("recompensasPendientes").GetInt32());Assert.False(tarjeta.GetProperty("llegadasIntegradas").GetBoolean());
    }
}
