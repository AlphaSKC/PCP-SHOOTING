using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class FechaAltaProductosTests
{
    [Fact]
    public async Task AltaAsignaRelojUtcYEdicionNoPermiteCambiarFecha()
    {
        var reloj = new RelojDisponibilidad(DateTimeOffset.Parse("2026-12-10T17:00:00Z"));
        using var app = new MercadoPagoApiTests.AppPago(s => { s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(reloj); });
        using var admin = app.Cliente("admin"); using var publico = app.Cliente(null);
        var alta = await admin.PostAsJsonAsync("/api/productos", new { sku = "F33", nombre = "Producto", esVendible = true, precio = 100, creadoEnUtc = "2000-01-01T00:00:00Z" });
        alta.EnsureSuccessStatusCode(); var id = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(reloj.Ahora.UtcDateTime, app.Leer(db => db.Productos.Single().CreadoEnUtc));
        var original = reloj.Ahora.UtcDateTime; reloj.Ahora = reloj.Ahora.AddDays(1);
        (await admin.PutAsJsonAsync($"/api/productos/{id}", new { sku = "F33", nombre = "Editado", esVendible = true, precio = 150, creadoEnUtc = reloj.Ahora })).EnsureSuccessStatusCode();
        Assert.Equal(original, app.Leer(db => db.Productos.Single().CreadoEnUtc));
        var ficha = await publico.GetFromJsonAsync<JsonElement>("/api/productos/F33");
        Assert.Equal(original, ficha.GetProperty("creadoEnUtc").GetDateTime());
        var gestion = await admin.GetFromJsonAsync<JsonElement>("/api/administracion/productos");
        Assert.Equal(original, gestion.GetProperty("elementos")[0].GetProperty("creadoEnUtc").GetDateTime());
    }
}
