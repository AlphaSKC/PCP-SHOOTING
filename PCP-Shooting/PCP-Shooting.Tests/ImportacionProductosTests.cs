using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ImportacionProductosTests
{
    internal const string Ruta="/api/administracion/productos/importacion";
    [Fact]
    public async Task ValidaSinEscribirAplicaLoteYReintentoNoRepiteStock()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var filas=Filas(); var r=await admin.PostAsJsonAsync(Ruta+"?soloValidar=true",filas); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        using(var scope=app.Services.CreateScope()) Assert.Empty(await scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>().Productos.ToListAsync());
        var key=Guid.NewGuid(); admin.DefaultRequestHeaders.Add("Idempotency-Key",key.ToString());
        r=await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",filas); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var resultado=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.True(resultado.GetProperty("aplicado").GetBoolean());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",filas)).StatusCode);
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            Assert.Equal(2,await db.Productos.CountAsync()); Assert.Equal(2,await db.MovimientosInventario.CountAsync());
            Assert.Equal(5,await db.MovimientosInventario.SumAsync(m=>m.VariacionCantidad));
            Assert.False((await db.MarcasAliadas.SingleAsync(m=>m.Nombre=="Marca Deco")).VisibleEnCarrusel);
        }
    }
    [Fact]
    public async Task ErrorDeUnaFilaNoEscribeNiCategoriasYClaveEsObligatoria()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",Filas())).StatusCode);
        var filas=new object[]{Filas()[0],new{sku="MAL",nombre="Sin precio",precio=-1,marca="No crear"}};
        var r=await admin.PostAsJsonAsync(Ruta,filas); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        Assert.False((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("valido").GetBoolean());
        admin.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());
        r=await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",filas); Assert.Equal(HttpStatusCode.UnprocessableEntity,r.StatusCode);
        var resultado=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal("error",resultado.GetProperty("filas")[1].GetProperty("resultado").GetString());
        using var scope=app.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Empty(await db.Productos.ToListAsync()); Assert.Empty(await db.Set<CategoriaTienda>().ToListAsync());
        Assert.False(await db.MarcasAliadas.AnyAsync(m=>m.Nombre=="No crear" || m.Nombre=="Marca Deco"));
        Assert.Empty(await db.Set<LoteImportacionProductos>().ToListAsync());
    }

    [Theory]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    public async Task ExigeAdministrador(string? rol,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var c=app.Cliente(rol);
        Assert.Equal(esperado,(await c.PostAsJsonAsync(Ruta,Filas())).StatusCode);
    }

    [Fact]
    public async Task UpsertConservaFotosYStockSiSeOmiteYReintentoNoDeshaceVenta()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var key=Guid.NewGuid(); admin.DefaultRequestHeaders.Add("Idempotency-Key",key.ToString());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",Filas())).StatusCode);
        Guid id; DateTime? fechaAlta;
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>(); var p=await db.Productos.SingleAsync(p=>p.Sku=="DEC-LOTE-A"); id=p.Id; fechaAlta=p.CreadoEnUtc; Assert.NotNull(fechaAlta);
            p.ImagenUrl="https://ejemplo.test/foto.png"; p.NotasMarkdown="- Nota";
            db.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=id,VariacionCantidad=-1,Tipo=TipoMovimientoInventario.Salida,RegistradoEnUtc=DateTime.UtcNow}); await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",Filas())).StatusCode);
        var cambio=new[]{new{sku="DEC-LOTE-A",nombre="Editado"}};
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",cambio)).StatusCode);
        admin.DefaultRequestHeaders.Remove("Idempotency-Key"); admin.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",cambio)).StatusCode);
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>(); var p=await db.Productos.SingleAsync(p=>p.Id==id);
            Assert.Equal("Editado",p.Nombre); Assert.Equal("https://ejemplo.test/foto.png",p.ImagenUrl); Assert.Equal("- Nota",p.NotasMarkdown);
            Assert.Equal(fechaAlta,p.CreadoEnUtc);
            Assert.Equal(1,await db.MovimientosInventario.Where(m=>m.ProductoId==id).SumAsync(m=>m.VariacionCantidad));
            Assert.Equal(2,await db.Productos.CountAsync()); Assert.True(p.Activo);
        }
    }

    [Fact]
    public async Task OpcionesTienenStockPropioYNoPermiteQuitarHistorial()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var filas=new[]{new{sku="CAM",nombre="Playera",categoriaProducto=2,nombreOpcion="Talla",opciones=new[]{new{sku="CAM-S",valor="S",precio=100m,existencia=4},new{sku="CAM-L",valor="L",precio=120m,existencia=6}}}};
        admin.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(Ruta+"?soloValidar=false",filas)).StatusCode);
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>(); var p=await db.Productos.Include(p=>p.Opciones).SingleAsync();
            Assert.Equal(100m,p.Precio); Assert.False(p.UsaTallas); Assert.Equal(2,p.Opciones.Count);
            Assert.Equal(10,await db.MovimientosInventario.Where(m=>m.OpcionId!=null).SumAsync(m=>m.VariacionCantidad));
            Assert.False(await db.MovimientosInventario.AnyAsync(m=>m.OpcionId==null));
        }
        var quitar=new[]{new{sku="CAM",nombre="Playera",opciones=Array.Empty<object>()}};
        var r=await admin.PostAsJsonAsync(Ruta,quitar); Assert.False((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("valido").GetBoolean());
    }

    [Theory]
    [InlineData("[{\"sku\":\"X\",\"nombre\":\"Adorno\",\"precio\":1.123}]")]
    [InlineData("[{\"sku\":\"X\",\"nombre\":\"Adorno\",\"precio\":1,\"existencia\":-1}]")]
    [InlineData("[{\"sku\":\"X\",\"nombre\":\"Adorno\",\"precio\":1,\"categoriaProducto\":1}]")]
    [InlineData("[{\"sku\":\"X\",\"nombre\":\"Adorno\",\"precio\":1,\"subcategoria\":\"Tipo sin raíz\"}]")]
    [InlineData("[{\"sku\":\"X\",\"nombre\":\"Adorno\",\"precio\":1},{\"sku\":\"X\",\"nombre\":\"Otro\",\"precio\":2}]")]
    [InlineData("[null]")]
    public async Task ReportaErroresPorFila(string json)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        using var body=new StringContent(json,System.Text.Encoding.UTF8,"application/json");
        var r=await admin.PostAsync(Ruta,body); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var resultado=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.False(resultado.GetProperty("valido").GetBoolean());
        Assert.Contains(resultado.GetProperty("filas").EnumerateArray(),f=>f.GetProperty("resultado").GetString()=="error");
    }
    internal static object[] Filas()=>new object[] {
        new{sku="DEC-LOTE-A",nombre="Adorno",precio=25m,existencia=2,publicado=true,categoria="Decorativos",subcategoria="Colección",marca="Marca Deco",categoriaProducto=3},
        new{sku="DEC-LOTE-B",nombre="Escultura",precio=40m,existencia=3,publicado=false,categoria="Decorativos",subcategoria="Colección",marca="Marca Deco",categoriaProducto=3}
    };
}
