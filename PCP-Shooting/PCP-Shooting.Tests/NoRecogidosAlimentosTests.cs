using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class NoRecogidosAlimentosTests
{
    [Fact]
    public async Task MermaNoPuedeConsumirApartadoAjenoYReintegrarSoloLiberaElPropio()
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var c=app.Cliente("admin");var p=await OrdenesAlimentosApiTests.Producto(app,stock:2);
        var id=Guid.NewGuid();var r=await c.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=id,partidas=new[]{new{productoId=p,cantidad=1}}});var o=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK,(await c.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=p,cantidad=1}}})).StatusCode);
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.Add(new PCP_Shooting.Persistence.Models.MovimientoInventario{Id=Guid.NewGuid(),ProductoId=p,Tipo=PCP_Shooting.Persistence.Models.TipoMovimientoInventario.Salida,VariacionCantidad=-1,RegistradoEnUtc=DateTime.UtcNow});await db.SaveChangesAsync();}
        var detalle=o.GetProperty("partidas")[0].GetProperty("id").GetGuid();var version=o.GetProperty("version").GetGuid();var op=Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{id}/no-recogido",new{idOperacion=op,version,motivo="Faltante físico",partidas=new[]{new{detalleId=detalle,cantidadMerma=1,cantidadReintegrada=0}}})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await c.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{id}/no-recogido",new{idOperacion=op,version,motivo="Reutilizable",partidas=new[]{new{detalleId=detalle,cantidadMerma=0,cantidadReintegrada=1}}})).StatusCode);
        using(var scope=app.Services.CreateScope()) {var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Equal(1,await db.Set<PCP_Shooting.Persistence.Models.DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadApartada));Assert.Equal(1,await db.MovimientosInventario.SumAsync(m=>m.VariacionCantidad));}
    }

    [Fact]
    public async Task ResolucionPermaneceDeshabilitadaParaProduccion()
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("admin");
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await c.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{Guid.NewGuid()}/no-recogido",new{idOperacion=Guid.NewGuid(),version=Guid.NewGuid(),motivo="No acudió",partidas=new[]{new{detalleId=Guid.NewGuid(),cantidadMerma=0,cantidadReintegrada=1}}})).StatusCode);
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    public async Task ResolucionSoloPersonalActivo(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var c=app.Cliente(actor);
        Assert.Equal(esperado,(await c.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{Guid.NewGuid()}/no-recogido",new{idOperacion=Guid.NewGuid(),version=Guid.NewGuid(),motivo="No recogió",partidas=new[]{new{detalleId=Guid.NewGuid(),cantidadMerma=0,cantidadReintegrada=1}}})).StatusCode);
    }

    [Fact]
    public async Task ReintegrarNoCreaEntradaYRechazaCantidadesVersionDestinoOReutilizacionInvalidos()
    {
        using var app=new ContenidoImagenesApiTests.App(true);using var admin=app.Cliente("recepcion");using var cliente=app.Cliente("cliente");
        var p=await OrdenesAlimentosApiTests.Producto(app,stock:2);var id=Guid.NewGuid();
        var r=await cliente.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=id,partidas=new[]{new{productoId=p,cantidad=2}}});var o=await r.Content.ReadFromJsonAsync<JsonElement>();
        var detalle=o.GetProperty("partidas")[0].GetProperty("id").GetGuid();var version=o.GetProperty("version").GetGuid();var ruta=$"/api/administracion/ordenes-alimentos/{id}/no-recogido";
        object Datos(Guid v,int merma,int reintegrada,Guid? d=null,string motivo="No recogió")=>new{idOperacion=Guid.NewGuid(),version=v,motivo,partidas=new[]{new{detalleId=d??detalle,cantidadMerma=merma,cantidadReintegrada=reintegrada}}};
        foreach(var datos in new[]{Datos(version,0,1),Datos(version,-1,3),Datos(version,0,2,Guid.NewGuid()),Datos(version,0,2,motivo:" ")})
            Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync(ruta,datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta,Datos(Guid.NewGuid(),0,2))).StatusCode);
        var valido=Datos(version,0,2);r=await admin.PostAsJsonAsync(ruta,valido);Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(ruta,valido)).StatusCode);
        o=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(PerfilesFactory.RecepcionId,o.GetProperty("resueltoPorId").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta,Datos(o.GetProperty("version").GetGuid(),0,2))).StatusCode);
        o=await cliente.GetFromJsonAsync<JsonElement>($"/api/ordenes-alimentos/{id}");Assert.Equal(JsonValueKind.Null,o.GetProperty("resueltoPorId").ValueKind);Assert.Equal(JsonValueKind.Null,o.GetProperty("motivoNoRecogido").ValueKind);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Single(await db.MovimientosInventario.ToListAsync());Assert.Equal(2,await db.MovimientosInventario.SumAsync(m=>m.VariacionCantidad));
        Assert.Equal(0,await db.Set<PCP_Shooting.Persistence.Models.DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadApartada));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ResuelveDestinoMixtoUnaVezSinAlterarPago(bool pagada)
    {
        using var app=new ContenidoImagenesApiTests.App(true); using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");
        var p=await OrdenesAlimentosApiTests.Producto(app,stock:4); var id=Guid.NewGuid();
        var r=await cliente.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=id,partidas=new[]{new{productoId=p,cantidad=3}}}); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var orden=await r.Content.ReadFromJsonAsync<JsonElement>(); var ruta=$"/api/administracion/ordenes-alimentos/{id}";
        if(pagada)
        {
            foreach(var estado in new[]{"EnPreparacion","Listo"})
            {r=await admin.PostAsJsonAsync(ruta+"/estado",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),estado});Assert.Equal(HttpStatusCode.OK,r.StatusCode);orden=await r.Content.ReadFromJsonAsync<JsonElement>();}
            r=await admin.PostAsJsonAsync(ruta+"/cobro",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),metodo="Tarjeta",referencia="T-1",importe=75m}); Assert.Equal(HttpStatusCode.OK,r.StatusCode);orden=await r.Content.ReadFromJsonAsync<JsonElement>();
        }
        var datos=new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),motivo="No acudió por su pedido",partidas=new[]{new{detalleId=orden.GetProperty("partidas")[0].GetProperty("id").GetGuid(),cantidadMerma=1,cantidadReintegrada=2}}};
        r=await admin.PostAsJsonAsync(ruta+"/no-recogido",datos); Assert.Equal(HttpStatusCode.OK,r.StatusCode); orden=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NoRecogido",orden.GetProperty("estado").GetString()); Assert.Equal(pagada?"Confirmado":"Pendiente",orden.GetProperty("estadoPago").GetString());
        Assert.Equal(pagada?75m:0m,orden.GetProperty("importeConfirmado").GetDecimal());
        var partida=orden.GetProperty("partidas")[0]; Assert.Equal(0,partida.GetProperty("cantidadApartada").GetInt32());Assert.Equal(1,partida.GetProperty("cantidadMerma").GetInt32());Assert.Equal(2,partida.GetProperty("cantidadReintegrada").GetInt32());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(ruta+"/no-recogido",datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta+"/entrega",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid()})).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Equal(3,await db.MovimientosInventario.Where(m=>m.ProductoId==p).SumAsync(m=>m.VariacionCantidad));
        Assert.Single(await db.MovimientosInventario.Where(m=>m.DetalleOrdenAlimentosId!=null).ToListAsync());
        var reporte=await admin.GetFromJsonAsync<JsonElement>("/api/reportes/ordenes-alimentos?fecha=NoRecogido");
        Assert.Equal(1,reporte.GetProperty("unidadesMerma").GetInt64());Assert.Equal(2,reporte.GetProperty("unidadesReintegradas").GetInt64());
        Assert.Equal(25m,reporte.GetProperty("valorMermaPrecioVenta").GetDecimal());Assert.Equal(0m,reporte.GetProperty("importePendiente").GetDecimal());
    }
}
