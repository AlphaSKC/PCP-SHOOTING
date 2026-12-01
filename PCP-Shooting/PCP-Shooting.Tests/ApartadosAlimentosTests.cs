using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ApartadosAlimentosTests
{
    [Fact]
    public async Task ApartaAlCrearSinSalidaFisicaYProtegeOtraOrdenCartaYAjusteManual()
    {
        using var app=new ContenidoImagenesApiTests.App(true); using var cliente=app.Cliente("cliente"); using var admin=app.Cliente("admin");
        var producto=await OrdenesAlimentosApiTests.Producto(app); var id=Guid.NewGuid();
        var datos=new{idOperacion=id,partidas=new[]{new{productoId=producto,cantidad=1}}};
        Assert.Equal(HttpStatusCode.OK,(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",datos)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=Guid.NewGuid(),partidas=datos.partidas})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/inventario/{producto}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=1,variacionCantidad=-1,motivo="Otra venta"})).StatusCode);
        var carta=await cliente.GetFromJsonAsync<JsonElement>("/api/alimentos");
        var p=Assert.Single(carta.GetProperty("elementos").EnumerateArray()); Assert.Equal(0,p.GetProperty("existencia").GetInt64()); Assert.True(p.GetProperty("agotado").GetBoolean());
        var inv=await admin.GetFromJsonAsync<JsonElement>("/api/inventario"); p=Assert.Single(inv.GetProperty("elementos").EnumerateArray());
        Assert.Equal(1,p.GetProperty("existencia").GetInt64()); Assert.Equal(1,p.GetProperty("apartada").GetInt64()); Assert.Equal(0,p.GetProperty("disponible").GetInt64());
        using var scope=app.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Single(await db.MovimientosInventario.ToListAsync());
    }

    [Fact]
    public async Task PagoDePedidoAnteriorNoConsumeApartadoDeAlimentos()
    {
        using var app=new ContenidoImagenesApiTests.App(true); using var cliente=app.Cliente("cliente"); using var admin=app.Cliente("admin");
        var producto=await OrdenesAlimentosApiTests.Producto(app); var viejo=Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK,(await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=viejo,partidas=new[]{new{productoId=producto,cantidad=1}}})).StatusCode);
        var pedido=new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=producto,cantidad=1}}};
        Assert.Equal(HttpStatusCode.OK,(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",pedido)).StatusCode);
        var pago=Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync($"/api/pedidos/{viejo}/pagos",new{idOperacion=pago,referenciaExterna=pago.ToString()})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsync($"/api/pagos/{pago}/confirmacion",null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=Guid.NewGuid(),partidas=pedido.partidas})).StatusCode);
    }

    [Fact]
    public async Task OrdenAnteriorSinApartadoDebeConseguirloAntesDePreparar()
    {
        using var app=new ContenidoImagenesApiTests.App(true); using var cliente=app.Cliente("cliente"); using var admin=app.Cliente("admin");
        var producto=await OrdenesAlimentosApiTests.Producto(app); var vieja=OrdenesAlimentosReporteTests.Orden(PerfilesFactory.AdminId,PerfilesFactory.ClienteId,producto,1,false);
        using(var scope=app.Services.CreateScope()) {var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>(); db.Add(vieja);await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.OK,(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=producto,cantidad=1}}})).StatusCode);
        var cambio=new{idOperacion=Guid.NewGuid(),version=vieja.Version,estado="EnPreparacion"};
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{vieja.Id}/estado",cambio)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync($"/api/inventario/{producto}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=0,variacionCantidad=1,motivo="Reposición"})).StatusCode);
        var r=await admin.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{vieja.Id}/estado",cambio); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var json=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(1,json.GetProperty("partidas")[0].GetProperty("cantidadApartada").GetInt32());
    }
}
