using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class RolBarraTests
{
    [Fact]
    public async Task ReintentarOrdenPropiaTampocoExponeReferenciaDeCobroABarra()
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var barra=app.Cliente("barra");using var recepcion=app.Cliente("recepcion");await AgregarBarra(app);
        var p=await OrdenesAlimentosApiTests.Producto(app);var id=Guid.NewGuid();var datos=new{idOperacion=id,partidas=new[]{new{productoId=p,cantidad=1}}};
        var r=await barra.PostAsJsonAsync("/api/ordenes-alimentos",datos);Assert.Equal(HttpStatusCode.OK,r.StatusCode);var o=await r.Content.ReadFromJsonAsync<JsonElement>();var ruta=$"/api/administracion/ordenes-alimentos/{id}";
        foreach(var estado in new[]{"EnPreparacion","Listo"}){r=await recepcion.PostAsJsonAsync(ruta+"/estado",new{idOperacion=Guid.NewGuid(),version=o.GetProperty("version").GetGuid(),estado});o=await r.Content.ReadFromJsonAsync<JsonElement>();}
        Assert.Equal(HttpStatusCode.OK,(await recepcion.PostAsJsonAsync(ruta+"/cobro",new{idOperacion=Guid.NewGuid(),version=o.GetProperty("version").GetGuid(),metodo="Tarjeta",referencia="PRIVADA",importe=25m})).StatusCode);
        r=await barra.PostAsJsonAsync("/api/ordenes-alimentos",datos);Assert.Equal(HttpStatusCode.OK,r.StatusCode);o=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(JsonValueKind.Null,o.GetProperty("referenciaCobro").ValueKind);
    }

    [Theory]
    [InlineData("/api/perfiles")]
    [InlineData("/api/administracion/pedidos")]
    [InlineData("/api/administracion/pagos")]
    [InlineData("/api/inventario")]
    [InlineData("/api/administracion/avisos")]
    [InlineData("/api/administracion/productos")]
    [InlineData("/api/administracion/portadas")]
    [InlineData("/api/reportes/ordenes-alimentos")]
    [InlineData("/api/reservas/mostrador/clientes?busqueda=cliente")]
    public async Task NoHeredaPermisosDeRecepcion(string ruta)
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var c=app.Cliente("barra");await AgregarBarra(app);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync(ruta)).StatusCode);
    }

    [Fact]
    public async Task BarraResuelveNoRecogidosSinAccesoAGestionDeInventario()
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var c=app.Cliente("barra");using var cliente=app.Cliente("cliente");await AgregarBarra(app);
        var p=await OrdenesAlimentosApiTests.Producto(app);var id=Guid.NewGuid();var r=await cliente.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=id,partidas=new[]{new{productoId=p,cantidad=1}}});var o=await r.Content.ReadFromJsonAsync<JsonElement>();
        var datos=new{idOperacion=Guid.NewGuid(),version=o.GetProperty("version").GetGuid(),motivo="No recogió",partidas=new[]{new{detalleId=o.GetProperty("partidas")[0].GetProperty("id").GetGuid(),cantidadMerma=0,cantidadReintegrada=1}}};
        r=await c.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{id}/no-recogido",datos);Assert.Equal(HttpStatusCode.OK,r.StatusCode);o=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(PerfilesFactory.BarraId,o.GetProperty("resueltoPorId").GetGuid());
        Assert.Equal(HttpStatusCode.OK,(await c.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{id}/no-recogido",datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync($"/api/inventario/{p}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=0,variacionCantidad=10,motivo="Entrada"})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PatchAsJsonAsync($"/api/perfiles/{PerfilesFactory.BarraId}/acceso",new{rol="Administrador",activo=true})).StatusCode);
    }

    [Fact]
    public async Task DominioTambienProhibeCobroYMostradorYAdministradorAsignaBarra()
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var admin=app.Cliente("admin");await AgregarBarra(app);
        var r=await admin.PatchAsJsonAsync($"/api/perfiles/{PerfilesFactory.ClienteId}/acceso",new{rol="Barra",activo=true});Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.Equal("Barra",(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("rol").GetString());
        using var scope=app.Services.CreateScope();var servicio=scope.ServiceProvider.GetRequiredService<IOrdenesAlimentosService>();
        var e=await Assert.ThrowsAsync<OperacionException>(()=>servicio.CrearAsync(PerfilesFactory.BarraId,new CrearOrdenAlimentos{IdOperacion=Guid.NewGuid(),NombreRecogida="Visita",Partidas=[new(Guid.NewGuid(),1)]},true,default));Assert.Equal(403,e.Status);
        e=await Assert.ThrowsAsync<OperacionException>(()=>servicio.CobrarAsync(PerfilesFactory.BarraId,Guid.NewGuid(),new RegistrarCobroAlimentos{IdOperacion=Guid.NewGuid(),Version=Guid.NewGuid(),Metodo=MetodoCobroAlimentos.Tarjeta,Referencia="TICKET",Importe=25m},default));Assert.Equal(403,e.Status);
    }

    internal static async Task AgregarBarra(ContenidoImagenesApiTests.App app)
    {
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        db.Add(new PerfilUsuario{Id=PerfilesFactory.BarraId,Nombre="Barra",Rol=(RolUsuario)3});await db.SaveChangesAsync();
    }

    [Fact]
    public async Task BarraPreparaYEntregaPeroNoCobraNiCreaMostrador()
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var barra=app.Cliente("barra");using var recepcion=app.Cliente("recepcion");using var cliente=app.Cliente("cliente");await AgregarBarra(app);
        Assert.Equal(HttpStatusCode.OK,(await barra.GetAsync("/api/administracion/ordenes-alimentos")).StatusCode);
        var p=await OrdenesAlimentosApiTests.Producto(app);var id=Guid.NewGuid();var datos=new{idOperacion=id,partidas=new[]{new{productoId=p,cantidad=1}}};
        var r=await cliente.PostAsJsonAsync("/api/ordenes-alimentos",datos);var orden=await r.Content.ReadFromJsonAsync<JsonElement>();var ruta=$"/api/administracion/ordenes-alimentos/{id}";
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.PostAsJsonAsync("/api/administracion/ordenes-alimentos",new{idOperacion=Guid.NewGuid(),nombreRecogida="Visita",partidas=datos.partidas})).StatusCode);
        foreach(var estado in new[]{"EnPreparacion","Listo"})
        {r=await barra.PostAsJsonAsync(ruta+"/estado",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),estado});Assert.Equal(HttpStatusCode.OK,r.StatusCode);orden=await r.Content.ReadFromJsonAsync<JsonElement>();}
        var pago=new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),metodo="Tarjeta",referencia="TICKET",importe=25m};
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.PostAsJsonAsync(ruta+"/cobro",pago)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await barra.PostAsJsonAsync(ruta+"/entrega",new{idOperacion=Guid.NewGuid(),version=pago.version})).StatusCode);
        r=await recepcion.PostAsJsonAsync(ruta+"/cobro",pago);Assert.Equal(HttpStatusCode.OK,r.StatusCode);orden=await r.Content.ReadFromJsonAsync<JsonElement>();
        var vista=await barra.GetFromJsonAsync<JsonElement>(ruta);Assert.Equal(JsonValueKind.Null,vista.GetProperty("referenciaCobro").ValueKind);Assert.Equal("Confirmado",vista.GetProperty("estadoPago").GetString());
        r=await barra.PostAsJsonAsync(ruta+"/entrega",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid()});Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        Assert.Equal("Entregado",(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task JwtDevuelveBarraComoTextoYReevaluaPermisosConElMismoToken()
    {
        using var app=new JwtBackendFactory();var id=Guid.NewGuid();
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.Add(new PerfilUsuario{Id=id,Nombre="Barra",Rol=(RolUsuario)3});await db.SaveChangesAsync();}
        using var c=app.Cliente(app.Token(id,"rol-falso"));var yo=await c.GetFromJsonAsync<JsonElement>("/api/usuarios/yo");Assert.Equal("Barra",yo.GetProperty("rol").GetString());
        Assert.Equal(HttpStatusCode.OK,(await c.GetAsync("/api/administracion/ordenes-alimentos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/api/perfiles")).StatusCode);
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();(await db.PerfilesUsuario.SingleAsync(p=>p.Id==id)).Rol=RolUsuario.Cliente;await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/api/administracion/ordenes-alimentos")).StatusCode);
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();var p=await db.PerfilesUsuario.SingleAsync(p=>p.Id==id);p.Rol=(RolUsuario)3;p.Activo=false;await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/api/administracion/ordenes-alimentos")).StatusCode);
    }
}
