using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class CartaF39Tests
{
    [Fact]
    public async Task GestionValidaLaCartaYOrdenaAntesDePaginar()
    {
        using var app = new ContenidoImagenesApiTests.App(true);
        using var admin = app.Cliente("admin");
        const string ruta = "/api/productos";
        var datos = new { sku = "F39", nombre = "Zeta", categoria = 1, precio = 30, esVendible = true,
            seccion = "  Cervezas  ", ordenCarta = 2, soloMayores = true };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(ruta, datos with { categoria = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(ruta, datos with { seccion = new string('a', 61) })).StatusCode);
        (await admin.PostAsJsonAsync(ruta, datos)).EnsureSuccessStatusCode();
        await OrdenesAlimentosApiTests.Producto(app);
        var gestion = await admin.GetFromJsonAsync<JsonElement>("/api/administracion/productos?busqueda=F39");
        var item = Assert.Single(gestion.GetProperty("elementos").EnumerateArray());
        Assert.Equal("Cervezas", item.GetProperty("seccion").GetString());
        Assert.True(item.GetProperty("soloMayores").GetBoolean());
        var pagina = await admin.GetFromJsonAsync<JsonElement>("/api/alimentos?tamanoPagina=1");
        var primero = pagina.GetProperty("elementos")[0];
        Assert.Equal("F39", primero.GetProperty("sku").GetString());
        Assert.Equal(2, primero.GetProperty("ordenCarta").GetInt32());
        var detalle = await admin.GetFromJsonAsync<JsonElement>("/api/alimentos/F39");
        Assert.Equal(primero.GetRawText(), detalle.GetRawText());
        var editar = ruta + "/" + item.GetProperty("id").GetGuid();
        (await admin.PutAsJsonAsync(editar, datos with { seccion = " ", soloMayores = false })).EnsureSuccessStatusCode();
        detalle = await admin.GetFromJsonAsync<JsonElement>("/api/alimentos/F39");
        Assert.Equal(JsonValueKind.Null, detalle.GetProperty("seccion").ValueKind);
        Assert.False(detalle.GetProperty("soloMayores").GetBoolean());
    }

    [Theory]
    [InlineData("/api/ordenes-alimentos")]
    [InlineData("/api/pedidos")]
    public async Task SoloLaCuentaAdultaPuedePedirEnLinea(string ruta)
    {
        using var app = new ContenidoImagenesApiTests.App(true);
        using var cliente = app.Cliente("cliente");
        var id = await OrdenesAlimentosApiTests.Producto(app);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        db.Productos.Single(p => p.Id == id).SoloMayores = true;
        await db.SaveChangesAsync();
        var datos = new { idOperacion = Guid.NewGuid(), partidas = new[] { new { productoId = id, cantidad = 1 } } };
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, datos)).StatusCode);
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")));
        var titular = new ClientePersona { Id = Guid.NewGuid(), UsuarioId = PerfilesFactory.ClienteId,
            NumeroCliente = "124578963", Nacimiento = hoy.AddYears(-18).AddDays(1) };
        db.Add(titular);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, datos)).StatusCode);
        titular.Nacimiento = hoy.AddYears(-18);
        await db.SaveChangesAsync();
        (await cliente.PostAsJsonAsync(ruta, datos)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task MostradorAdmiteVerificacionPresencialSinCuenta()
    {
        using var app = new ContenidoImagenesApiTests.App(true);
        using var recepcion = app.Cliente("recepcion");
        var id = await OrdenesAlimentosApiTests.Producto(app);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        db.Productos.Single(p => p.Id == id).SoloMayores = true;
        await db.SaveChangesAsync();
        var datos = new { idOperacion = Guid.NewGuid(), nombreRecogida = "Visita", partidas = new[] { new { productoId = id, cantidad = 1 } } };
        (await recepcion.PostAsJsonAsync("/api/administracion/ordenes-alimentos", datos)).EnsureSuccessStatusCode();
    }
}
