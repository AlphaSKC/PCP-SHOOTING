using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class OpcionesProductoTests
{
    [Fact]
    public async Task ConfiguraOpcionesConPrecioYStockPorVarianteYPedidoExigeSeleccion()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin"); using var cliente=app.Cliente("cliente");
        var id=Guid.NewGuid(); using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            db.Productos.Add(new Producto{Id=id,Sku=id.ToString(),Nombre="Escultura decorativa",Categoria=CategoriaProducto.ReplicaDecorativa,EsVendible=true,Precio=10m}); await db.SaveChangesAsync();
        }
        var r=await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",new{nombreOpcion="Acabado",opciones=new[]{new{sku="DEC-MATE",valor="Mate",precio=50m},new{sku="DEC-BRILLO",valor="Brillante",precio=75m}}});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode); var gestion=await r.Content.ReadFromJsonAsync<JsonElement>();
        var opcion=gestion.GetProperty("opciones")[0].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=opcion,tipo=0,variacionCantidad=2,motivo="Entrada"})).StatusCode);
        var catalogo=await cliente.GetFromJsonAsync<JsonElement>("/api/productos");
        Assert.Equal(50m,catalogo.GetProperty("elementos")[0].GetProperty("precio").GetDecimal());
        Assert.Equal(2,catalogo.GetProperty("elementos")[0].GetProperty("opciones")[0].GetProperty("existencia").GetInt64());
        Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=id,cantidad=1}}})).StatusCode);
        r=await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=id,opcionId=opcion,cantidad=1}}});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var pedido=(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var detalle=await cliente.GetFromJsonAsync<JsonElement>($"/api/pedidos/{pedido}");
        Assert.Equal(50m,detalle.GetProperty("total").GetDecimal());
        Assert.Equal(opcion,detalle.GetProperty("detalles")[0].GetProperty("opcionId").GetGuid());
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",new{version=gestion.GetProperty("version").GetGuid(),nombreOpcion="Acabado",opciones=new[]{new{sku="DEC-MATE",valor="Mate actualizado",precio=99m,activa=false},new{sku="DEC-BRILLO",valor="Brillante",precio=75m,activa=true}}})).StatusCode);
        var pago=Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync($"/api/pedidos/{pedido}/pagos",new{idOperacion=pago,referenciaExterna=pago.ToString()})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsync($"/api/pagos/{pago}/confirmacion",null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsync($"/api/pagos/{pago}/confirmacion",null)).StatusCode);
        detalle=await cliente.GetFromJsonAsync<JsonElement>($"/api/pedidos/{pedido}");
        Assert.Equal(50m,detalle.GetProperty("total").GetDecimal());
        Assert.Equal("Mate",detalle.GetProperty("detalles")[0].GetProperty("opcionValor").GetString());
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=id,opcionId=opcion,cantidad=1}}})).StatusCode);
        using var verificar=app.Services.CreateScope(); var contexto=verificar.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Equal(1L,await contexto.MovimientosInventario.Where(m=>m.OpcionId==opcion).SumAsync(m=>(long)m.VariacionCantidad));
        Assert.Single(await contexto.MovimientosInventario.Where(m=>m.DetallePedidoId!=null).ToListAsync());
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    [InlineData("admin",HttpStatusCode.OK)]
    public async Task SoloAdministradorConfiguraOpciones(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var cliente=app.Cliente(actor); var id=await Crear(app);
        Assert.Equal(esperado,(await cliente.PutAsJsonAsync($"/api/productos/{id}/opciones",Datos())).StatusCode);
    }

    [Fact]
    public async Task HistorialVersionSkuYCambioDeModalidadProtegidos()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin"); var id=await Crear(app);
        var respuesta=await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",Datos()); var datos=await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var opcion=datos.GetProperty("opciones")[0].GetProperty("id").GetGuid(); var version=datos.GetProperty("version").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",Datos())).StatusCode);
        await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=opcion,tipo=0,variacionCantidad=1,motivo="Alta"});
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",new{version,nombreOpcion=(string?)null,opciones=Array.Empty<object>()})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/productos",new{sku="VAR-MATE",nombre="Otro artículo",categoria=3,esVendible=true,precio=10m})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=0,variacionCantidad=1,motivo="Sin selección"})).StatusCode);
        var otro=await Crear(app);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/productos/{otro}/opciones",Datos())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync($"/api/inventario/{otro}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=opcion,tipo=0,variacionCantidad=1,motivo="Ajena"})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync($"/api/productos/{otro}/opciones",new{nombreOpcion="Acabado",opciones=new[]{new{sku="OTRA-OPCION",valor="Otro",precio=10m}}})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/inventario/{otro}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=opcion,tipo=0,variacionCantidad=1,motivo="Ajena"})).StatusCode);
    }

    [Fact]
    public async Task CadaOpcionTieneSuPropioSaldoYAdmitePartidasDelMismoProducto()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin"); using var cliente=app.Cliente("cliente"); var id=await Crear(app);
        var respuesta=await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",new{nombreOpcion="Acabado",opciones=new[]{new{sku="VAR-A",valor="Mate",precio=20m},new{sku="VAR-B",valor="Brillo",precio=30m}}});
        var gestion=await respuesta.Content.ReadFromJsonAsync<JsonElement>(); var a=gestion.GetProperty("opciones")[0].GetProperty("id").GetGuid(); var b=gestion.GetProperty("opciones")[1].GetProperty("id").GetGuid();
        await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=a,tipo=0,variacionCantidad=1,motivo="Entrada A"});
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=id,opcionId=b,cantidad=1}}})).StatusCode);
        await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=b,tipo=0,variacionCantidad=1,motivo="Entrada B"});
        respuesta=await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=id,opcionId=a,cantidad=1},new{productoId=id,opcionId=b,cantidad=1}}});
        Assert.Equal(HttpStatusCode.OK,respuesta.StatusCode); var pedido=(await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(50m,(await cliente.GetFromJsonAsync<JsonElement>($"/api/pedidos/{pedido}")).GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task ConversionNoReparteStockYDesactivarTodoOcultaOpcionesPublicas()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin"); var id=await Crear(app);
        await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=0,variacionCantidad=1,motivo="Saldo previo"});
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",Datos())).StatusCode);
        await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=1,variacionCantidad=-1,motivo="Vaciar saldo"});
        var respuesta=await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",Datos()); Assert.Equal(HttpStatusCode.OK,respuesta.StatusCode);
        var gestion=await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",Datos(gestion.GetProperty("version").GetGuid(),false))).StatusCode);
        var catalogo=await admin.GetFromJsonAsync<JsonElement>("/api/productos"); var producto=catalogo.GetProperty("elementos")[0];
        Assert.Empty(producto.GetProperty("opciones").EnumerateArray()); Assert.Equal(JsonValueKind.Null,producto.GetProperty("precio").ValueKind); Assert.True(producto.GetProperty("agotado").GetBoolean());
    }

    private static object Datos(Guid? version=null,bool activa=true)=>new{version,nombreOpcion="Acabado",opciones=new[]{new{sku="VAR-MATE",valor="Mate",precio=20m,activa}}};
    private static async Task<Guid> Crear(ContenidoImagenesApiTests.App app)
    {
        _=app.Services; using var scope=app.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>(); var id=Guid.NewGuid();
        db.Productos.Add(new Producto{Id=id,Sku=id.ToString(),Nombre="Objeto decorativo",Categoria=CategoriaProducto.ReplicaDecorativa,EsVendible=true,Precio=10m}); await db.SaveChangesAsync(); return id;
    }
}
