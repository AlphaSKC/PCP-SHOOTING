using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClipWebhookPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task AvisoDurableSeReanudaConOtroContextoYNoDuplicaInventario()
    {
        var opciones = Options.Create(new ClipSandboxOptions { Enabled = true, CheckoutEnabled = true, ApiKey = "test_public", SecretKey = "private-test", WebhookUrl = "https://api.example.test/api/webhooks/clip" });
        var aprobado = false; var remoto = Guid.NewGuid(); var referencia = Guid.Empty; string? callback = null; var posts = 0;
        using var handler = new MercadoPagoApiTests.PagoHandler { Responder = req => {
            if (req.Method == HttpMethod.Post) {
                posts++; using var json = JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
                referencia = json.RootElement.GetProperty("external_reference").GetGuid(); remoto = Guid.NewGuid();
                if (json.RootElement.TryGetProperty("webhook_url", out var url)) callback = url.GetString();
            }
            return MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 100, currency = "MXN", external_reference = referencia.ToString(),
                status = aprobado ? "approved" : "pending", status_detail = new { code = aprobado ? "AP-PAI01" : "PE-3DS01" }, affiliation = new { merchant_name = "PCP SANDBOX" } });
        } };
        var clients = new MercadoPagoApiTests.ClientesHttp(handler);
        Guid id; string token;
        await using (var db = fixture.CrearContext()) {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$", await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            var tx = new TransaccionesPersistence(db); var escritura = new EscriturasService(db, tx);
            var usuario = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Webhook PG" };
            db.PerfilesUsuario.Add(usuario); await db.SaveChangesAsync();
            var producto = (await escritura.GuardarProductoAsync(null, new GuardarProducto { Sku = "CLIP-WH-PG", Nombre = "Playera", EsVendible = true, Precio = 100 }, default)).Id;
            await escritura.RegistrarMovimientoAsync(producto, new RegistrarMovimiento { IdOperacion = Guid.NewGuid(), Tipo = TipoMovimientoInventario.Entrada, VariacionCantidad = 5, Motivo = "Inicial" }, default);
            async Task<Guid> Pedido() => (await escritura.CrearPedidoAsync(usuario.Id, new CrearPedido { IdOperacion = Guid.NewGuid(), Partidas = new() { new() { ProductoId = producto, Cantidad = 1 } } }, default)).Id;
            var checkout = new ClipCheckoutService(db, tx, clients, opciones, new ClipSandboxService(clients, opciones), escritura, TimeProvider.System);
            CrearPagoClip Datos(Guid op) => new() { IdOperacion = op, CardToken = Guid.NewGuid().ToString(), Email = "pg@example.test", Telefono = "5555555555" };
            var viejo = Guid.NewGuid(); await checkout.CrearAsync(usuario.Id, "pedidos", await Pedido(), Datos(viejo), default);
            await db.Database.OpenConnectionAsync();
            async Task Sql(string sql) { await using var c = db.Database.GetDbConnection().CreateCommand(); c.CommandText = sql; await c.ExecuteNonQueryAsync(); }
            var migracion = new WebhookPagosClip();
            foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.DownOperations.Where(o => o is not SqlOperation).ToArray(), db.Model)) await Sql(c.CommandText);
            foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.UpOperations, db.Model)) await Sql(c.CommandText);
            db.ChangeTracker.Clear(); Assert.Null((await db.IntentosPagoClip.SingleAsync()).WebhookTokenHash);
            opciones.Value.WebhookEnabled = true; id = Guid.NewGuid();
            await checkout.CrearAsync(usuario.Id, "pedidos", await Pedido(), Datos(id), default);
            token = new Uri(callback!).Query.Split('=')[1];
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), (await db.IntentosPagoClip.AsNoTracking().SingleAsync(i => i.Id == id)).WebhookTokenHash);
            var webhook = new ClipWebhookService(db, tx, opciones, checkout, TimeProvider.System);
            await Sql("CREATE FUNCTION fallo_aviso_clip() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallo_aviso_clip BEFORE UPDATE OF \"WebhookPendiente\" ON \"IntentosPagoClip\" FOR EACH ROW EXECUTE FUNCTION fallo_aviso_clip();");
            await Assert.ThrowsAsync<DbUpdateException>(() => webhook.RecibirAsync(id, token, new(remoto, "payments-api", "UPDATE"), default)); db.ChangeTracker.Clear();
            Assert.False((await db.IntentosPagoClip.SingleAsync(i => i.Id == id)).WebhookPendiente);
            await Sql("DROP TRIGGER fallo_aviso_clip ON \"IntentosPagoClip\"; DROP FUNCTION fallo_aviso_clip();");
            await webhook.RecibirAsync(id, token, new(remoto, "payments-api", "UPDATE"), default);
            var guardia = migracion.DownOperations.OfType<SqlOperation>().First(); await Assert.ThrowsAsync<Npgsql.PostgresException>(() => Sql(guardia.Sql));
            db.ChangeTracker.Clear(); (await db.IntentosPagoClip.SingleAsync(i => i.Id == id)).WebhookTokenHash = new string('A',64);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
            Assert.True((await db.IntentosPagoClip.SingleAsync(i => i.Id == id)).WebhookPendiente);
        }
        aprobado = true;
        await using (var db = fixture.CrearContext()) {
            var tx = new TransaccionesPersistence(db); var escritura = new EscriturasService(db,tx);
            var checkout = new ClipCheckoutService(db,tx,clients,opciones,new ClipSandboxService(clients,opciones),escritura,TimeProvider.System);
            var webhook = new ClipWebhookService(db,tx,opciones,checkout,TimeProvider.System);
            await webhook.ProcesarAsync(id, default); await webhook.RecibirAsync(id, token, new(remoto,"payments-api","UPDATE"), default); await webhook.ProcesarAsync(id, default);
            Assert.NotNull((await db.IntentosPagoClip.SingleAsync(i => i.Id == id)).AplicadoEnUtc);
            Assert.False((await db.IntentosPagoClip.SingleAsync(i => i.Id == id)).WebhookPendiente);
            Assert.Single(await db.MovimientosInventario.Where(m => m.DetallePedidoId != null).ToListAsync()); Assert.Equal(2,posts);
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname=current_schema() AND c.relname='IntentosPagoClip' AND c.relrowsecurity
                  AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
                """).SingleAsync());
        }
    }
}
