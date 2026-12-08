using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClipCheckoutPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task CobroConFaltanteQuedaConciliableSinDescuentoParcialYReintentaSinCobrarOtraVez()
    {
        await using var db = fixture.CrearContext(); var tx = new TransaccionesPersistence(db); var escrituras = new EscriturasService(db, tx);
        var usuario = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Clip PG" }; db.PerfilesUsuario.Add(usuario); await db.SaveChangesAsync();
        var productos = new List<Guid>();
        for (var i = 0; i < 2; i++) {
            var producto = (await escrituras.GuardarProductoAsync(null, new GuardarProducto { Sku = Guid.NewGuid().ToString(), Nombre = "Playera", EsVendible = true, Precio = 12.50m }, default)).Id;
            productos.Add(producto);
            await escrituras.RegistrarMovimientoAsync(producto, new RegistrarMovimiento { IdOperacion = Guid.NewGuid(), Tipo = TipoMovimientoInventario.Entrada, VariacionCantidad = 1, Motivo = "Prueba" }, default);
        }
        var pedido = await escrituras.CrearPedidoAsync(usuario.Id, new CrearPedido { IdOperacion = Guid.NewGuid(), Partidas = productos.Select(p => new PartidaPedido { ProductoId = p, Cantidad = 1 }).ToList() }, default);
        var intento = Guid.NewGuid(); var remoto = Guid.NewGuid(); var aprobado = false; var posts = 0;
        using var handler = new MercadoPagoApiTests.PagoHandler { Responder = request => {
            if (request.Method == HttpMethod.Post) posts++;
            return MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 25m, currency = "MXN", external_reference = intento.ToString(),
                status = aprobado ? "approved" : "pending", status_detail = new { code = aprobado ? "AP-PAI01" : "PE-3DS01" },
                affiliation = new { merchant_name = "PCP SANDBOX" }, pending_action = new { url = "https://3ds.payclip.com?transaction=test" } });
        } };
        var clients = new MercadoPagoApiTests.ClientesHttp(handler);
        var opciones = Options.Create(new ClipSandboxOptions { Enabled = true, CheckoutEnabled = true, ApiKey = "test_public", SecretKey = "private-test" });
        var servicio = new ClipCheckoutService(db, tx, clients, opciones, new ClipSandboxService(clients, opciones), escrituras, TimeProvider.System);
        await servicio.CrearAsync(usuario.Id, "pedidos", pedido.Id, new CrearPagoClip { IdOperacion = intento, CardToken = Guid.NewGuid().ToString(), Email = "pg@example.test", Telefono = "5555555555" }, default);
        await escrituras.RegistrarMovimientoAsync(productos[1], new RegistrarMovimiento { IdOperacion = Guid.NewGuid(), Tipo = TipoMovimientoInventario.Salida, VariacionCantidad = -1, Motivo = "Otra venta" }, default);
        aprobado = true;
        var pendiente = await servicio.ConsultarAsync(usuario.Id, intento, false, default);
        Assert.False(pendiente.Aplicado); Assert.True(pendiente.RequiereRevision);
        Assert.Empty(await db.MovimientosInventario.Where(m => m.DetallePedidoId != null).ToArrayAsync());
        await escrituras.RegistrarMovimientoAsync(productos[1], new RegistrarMovimiento { IdOperacion = Guid.NewGuid(), Tipo = TipoMovimientoInventario.Entrada, VariacionCantidad = 1, Motivo = "Reposición" }, default);
        Assert.True((await servicio.ConsultarAsync(usuario.Id, intento, false, default)).Aplicado);
        Assert.True((await servicio.ConsultarAsync(usuario.Id, intento, false, default)).Aplicado);
        Assert.Equal(2, await db.MovimientosInventario.CountAsync(m => m.DetallePedidoId != null)); Assert.Equal(1, posts);
    }
}
