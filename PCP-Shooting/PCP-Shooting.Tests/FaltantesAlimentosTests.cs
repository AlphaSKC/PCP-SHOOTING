using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class FaltantesAlimentosTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task FaltanteBloqueaOperacionesYOrdenPagadaSoloSeResuelveAlReponer(bool pagada, bool recuperacionParcial)
    {
        using var app = new ContenidoImagenesApiTests.App(true);
        await RolBarraTests.AgregarBarra(app);
        using var cliente = app.Cliente("cliente");
        using var admin = app.Cliente("recepcion");
        using var barra = app.Cliente("barra");
        var producto = await OrdenesAlimentosApiTests.Producto(app, stock: 2);
        var id = Guid.NewGuid();
        var ruta = $"/api/administracion/ordenes-alimentos/{id}";
        var orden = await Leer(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",
            new { idOperacion = id, partidas = new[] { new { productoId = producto, cantidad = 2 } } }));
        Guid Version() => orden.GetProperty("version").GetGuid();
        var detalleId = orden.GetProperty("partidas")[0].GetProperty("id").GetGuid();
        foreach (var estado in new[] { "EnPreparacion", "Listo" })
            orden = await Leer(await barra.PostAsJsonAsync(ruta + "/estado", new { idOperacion = Guid.NewGuid(), version = Version(), estado }));

        object Cobrar() => new { idOperacion = Guid.NewGuid(), version = Version(), metodo = "Tarjeta", referencia = "PAGO-01", importe = 50m };
        if (pagada) orden = await Leer(await admin.PostAsJsonAsync(ruta + "/cobro", Cobrar()));
        await Ajuste(-1);
        var faltante = Guid.NewGuid();
        var reportar = new { idOperacion = faltante, version = Version(), detalleId, cantidad = recuperacionParcial ? 2 : 1, motivo = "Faltante durante preparación" };
        orden = await Leer(await barra.PostAsJsonAsync(ruta + "/faltantes", reportar));
        Assert.True(orden.GetProperty("tieneFaltantesAbiertos").GetBoolean());
        (await barra.PostAsJsonAsync(ruta + "/faltantes", reportar)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(ruta + (pagada ? "/entrega" : "/cobro"),
            pagada ? new { idOperacion = Guid.NewGuid(), version = Version() } : Cobrar())).StatusCode);
        var vistaCliente = await cliente.GetFromJsonAsync<JsonElement>($"/api/ordenes-alimentos/{id}");
        Assert.True(vistaCliente.GetProperty("tieneFaltantesAbiertos").GetBoolean());
        Assert.Equal(JsonValueKind.Null, vistaCliente.GetProperty("faltantes").ValueKind);
        var cierre = new
        {
            idOperacion = Guid.NewGuid(), version = Version(), motivo = "Sin reposición posible",
            partidas = new[] { new { detalleId, cantidadMerma = recuperacionParcial ? 0 : 1, cantidadReintegrada = recuperacionParcial ? 1 : 0, cantidadSinExistencia = 1 } }
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await barra.PostAsJsonAsync(ruta + "/cierre-por-faltante", cierre)).StatusCode);
        if (pagada)
        {
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(ruta + "/cierre-por-faltante", cierre)).StatusCode);
            var resolver = new { idOperacion = Guid.NewGuid(), version = Version(), motivo = "Reposición verificada" };
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(ruta + $"/faltantes/{faltante}/resolver", resolver)).StatusCode);
            await Ajuste(1);
            orden = await Leer(await admin.PostAsJsonAsync(ruta + $"/faltantes/{faltante}/resolver", resolver));
            Assert.Equal(50m, orden.GetProperty("importeConfirmado").GetDecimal());
            orden = await Leer(await barra.PostAsJsonAsync(ruta + "/entrega", new { idOperacion = Guid.NewGuid(), version = Version() }));
            Assert.Equal("Entregado", orden.GetProperty("estado").GetString());
        }
        else
        {
            orden = await Leer(await admin.PostAsJsonAsync(ruta + "/cierre-por-faltante", cierre));
            Assert.Equal("CerradaPorFaltante", orden.GetProperty("estado").GetString());
            Assert.Equal(0m, orden.GetProperty("importeConfirmado").GetDecimal());
            Assert.Equal(1, orden.GetProperty("partidas")[0].GetProperty("cantidadSinExistencia").GetInt32());
            (await admin.PostAsJsonAsync(ruta + "/cierre-por-faltante", cierre)).EnsureSuccessStatusCode();
            using var reportes = app.Cliente("admin");
            var reporte = await reportes.GetFromJsonAsync<JsonElement>("/api/reportes/ordenes-alimentos?estado=CerradaPorFaltante");
            Assert.Equal(0m, reporte.GetProperty("importePendiente").GetDecimal());
        }
        Assert.False(orden.GetProperty("tieneFaltantesAbiertos").GetBoolean());
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Equal(0, await db.Set<DetalleOrdenAlimentos>().SumAsync(d => d.CantidadApartada));
        Assert.Equal(pagada ? -2 : recuperacionParcial ? 0 : -1, await db.MovimientosInventario.Where(m => m.DetalleOrdenAlimentosId == detalleId).SumAsync(m => m.VariacionCantidad));

        async Task Ajuste(int diferencia)
        {
            using var alcance = app.Services.CreateScope();
            var contexto = alcance.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            contexto.Add(new MovimientoInventario { Id = Guid.NewGuid(), ProductoId = producto, VariacionCantidad = diferencia,
                Tipo = diferencia > 0 ? TipoMovimientoInventario.Entrada : TipoMovimientoInventario.Salida, RegistradoEnUtc = DateTime.UtcNow });
            await contexto.SaveChangesAsync();
        }
    }

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta)
    {
        Assert.True(respuesta.IsSuccessStatusCode, await respuesta.Content.ReadAsStringAsync());
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }
}
