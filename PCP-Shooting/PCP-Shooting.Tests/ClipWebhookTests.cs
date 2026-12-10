using System.Net.Http.Json;
using System.Net;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Domain.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClipWebhookTests
{
    [Fact]
    public async Task LoteDeWebhooksProcesaSinDependerDeLaConciliacionProgramadaAnterior()
    {
        using var s = new Escenario("reservas"); await s.Iniciar(); s.Aprobado = true;
        Assert.False(s.App.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value.ConciliacionEnabled);
        (await s.Notificar()).EnsureSuccessStatusCode();
        using var worker = ActivatorUtilities.CreateInstance<ClipWebhookWorker>(s.App.Services);
        await worker.ProcesarLoteAsync(default);
        Assert.NotNull(s.App.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
    }
    [Fact]
    public async Task AvisoMasNuevoSeConservaAlTerminarLaConsultaAnterior()
    {
        using var s = new Escenario("reservas"); await s.Iniciar(); (await s.Notificar()).EnsureSuccessStatusCode();
        var responder = s.App.Handler.Responder; var nuevo = Guid.NewGuid();
        s.App.Handler.Responder = req => {
            if (req.Method == HttpMethod.Get) s.App.Leer(db => { db.IntentosPagoClip.Single().WebhookVersion = nuevo; return db.SaveChanges(); });
            return responder(req);
        };
        await s.Procesar();
        Assert.Equal(nuevo, s.App.Leer(db => db.IntentosPagoClip.Single().WebhookVersion));
        Assert.True(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookPendiente));
        Assert.True(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookProximaConsultaEnUtc) <= s.Reloj.Ahora.UtcDateTime);
    }

    [Theory]
    [InlineData("http://api.example.test/api/webhooks/clip")]
    [InlineData("https://api.example.test/api/webhooks/clip?token=privado")]
    [InlineData("https://user:secret@api.example.test/api/webhooks/clip")]
    public async Task ConfiguracionDeCallbackInvalidaImpideCrearUnCargo(string url)
    {
        using var s = new Escenario("reservas"); s.App.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value.WebhookUrl = url;
        await s.Iniciar(HttpStatusCode.ServiceUnavailable); Assert.Equal(0, s.App.Handler.Llamadas);
    }
    [Theory]
    [InlineData("reservas")]
    [InlineData("pedidos")]
    public async Task AvisoNoConfirmaPorSuBodyYLaConsultaAutenticadaAplicaUnaSolaVez(string tipo)
    {
        using var s = new Escenario(tipo); await s.Iniciar();
        var antes = s.App.Handler.Llamadas;
        (await s.Notificar(new { id = s.Remoto, origin = "payments-api", event_type = "UPDATE", status = "approved", amount = 0 })).EnsureSuccessStatusCode();
        Assert.Equal(antes, s.App.Handler.Llamadas); Assert.True(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookPendiente));
        Assert.False(s.App.Leer(db => db.IntentosPagoClip.Single().AplicadoEnUtc.HasValue));
        await s.Procesar(); Assert.False(s.App.Leer(db => db.IntentosPagoClip.Single().AplicadoEnUtc.HasValue));
        s.Aprobado = true; s.Reloj.Ahora = s.Reloj.Ahora.AddSeconds(31);
        await s.Procesar(); Assert.True(s.App.Leer(db => db.IntentosPagoClip.Single().AplicadoEnUtc.HasValue));
        Assert.False(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookPendiente));
        var llamadas = s.App.Handler.Llamadas;
        (await s.Notificar()).EnsureSuccessStatusCode(); await s.Procesar();
        Assert.Equal(llamadas, s.App.Handler.Llamadas); Assert.Equal(1, s.Posts);
        if (tipo == "reservas") Assert.Equal(EstadoPago.Confirmado, s.App.Leer(db => db.PagosReserva.Single().Estado));
        else { Assert.Equal(EstadoPedido.Pagado, s.App.Leer(db => db.Pedidos.Single().Estado)); Assert.Equal(9, s.App.Leer(db => db.MovimientosInventario.Sum(m => m.VariacionCantidad))); }
    }

    [Fact]
    public async Task CallbackRecuperaIdPerdidoTrasTimeoutSinRepetirCargo()
    {
        using var s = new Escenario("reservas"); s.FallaPost = true;
        await s.Iniciar(HttpStatusCode.BadGateway);
        Assert.Null(s.App.Leer(db => db.IntentosPagoClip.Single().PaymentId));
        s.Aprobado = true;
        (await s.Notificar()).EnsureSuccessStatusCode(); await s.Procesar();
        Assert.Equal(s.Remoto, s.App.Leer(db => db.IntentosPagoClip.Single().PaymentId));
        Assert.NotNull(s.App.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc)); Assert.Equal(1, s.Posts);
    }

    [Fact]
    public async Task TokenIncorrectoOrigenAjenoYIdRemotoIncompatibleNoEncolan()
    {
        using var s = new Escenario("reservas"); await s.Iniciar(); using var publico = s.App.Cliente(null);
        Assert.Equal(HttpStatusCode.NotFound, (await publico.PostAsJsonAsync($"/api/webhooks/clip/{s.Intento}?token={new string('a',64)}",
            new { id = s.Remoto, origin = "payments-api", event_type = "UPDATE" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Notificar(new { id = s.Remoto, origin = "checkout-api", event_type = "UPDATE" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Notificar(new { id = s.Remoto, origin = "payments-api", event_type = "DELETE" })).StatusCode);
        (await s.Notificar(new { id = Guid.NewGuid(), origin = "payments-api", event_type = "UPDATE" })).EnsureSuccessStatusCode();
        Assert.False(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookPendiente)); Assert.Equal(2, s.App.Handler.Llamadas);
    }

    [Theory]
    [InlineData("importe")]
    [InlineData("referencia")]
    public async Task DatosVerificadosIncompatiblesNoAplicanPagoYConservanReintento(string fallo)
    {
        using var s = new Escenario("reservas"); await s.Iniciar(); s.Aprobado = true;
        if (fallo == "importe") s.Importe = 101; else s.Referencia = Guid.NewGuid().ToString();
        (await s.Notificar()).EnsureSuccessStatusCode();
        await Assert.ThrowsAsync<OperacionException>(() => s.Procesar());
        Assert.Null(s.App.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
        Assert.True(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookPendiente));
        Assert.Equal(1, s.App.Leer(db => db.IntentosPagoClip.Single().WebhookFallos));
        Assert.True(s.App.Leer(db => db.IntentosPagoClip.Single().WebhookProximaConsultaEnUtc) > s.Reloj.Ahora.UtcDateTime);
    }

    [Fact]
    public async Task ErrorDeClipSeReintentaDesdePersistenciaSinOtraNotificacion()
    {
        using var s = new Escenario("reservas"); await s.Iniciar(); s.FallaGet = true;
        (await s.Notificar()).EnsureSuccessStatusCode(); await Assert.ThrowsAsync<OperacionException>(() => s.Procesar());
        var llamadas = s.App.Handler.Llamadas; await s.Procesar(); Assert.Equal(llamadas, s.App.Handler.Llamadas);
        s.FallaGet = false; s.Aprobado = true; s.Reloj.Ahora = s.Reloj.Ahora.AddSeconds(11);
        await s.Procesar(); Assert.NotNull(s.App.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc)); Assert.Equal(1, s.Posts);
    }

    [Fact]
    public async Task EntornoAjenoNoProcesaYBanderaApagadaNoPublicaCallback()
    {
        using var s = new Escenario("reservas"); await s.Iniciar();
        s.App.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value.Environment = EntornoClip.Production;
        (await s.Notificar()).EnsureSuccessStatusCode(); await s.Procesar(); Assert.Equal(2, s.App.Handler.Llamadas);
        using var apagado = new Escenario("reservas"); apagado.App.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value.WebhookEnabled = false;
        await apagado.Iniciar(); Assert.Null(apagado.Callback); Assert.Null(apagado.App.Leer(db => db.IntentosPagoClip.Single().WebhookTokenHash));
    }

    [Fact]
    public async Task NuevoPagoIncluyeCallbackPrivadoSinExponerTokenEnLaRespuesta()
    {
        using var app = App(); var destino = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        string? callback = null;
        app.Handler.Responder = req => {
            if (req.Method == HttpMethod.Post) {
                using var body = JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
                Assert.True(body.RootElement.TryGetProperty("webhook_url", out var url)); callback = url.GetString();
            }
            return MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 100, currency = "MXN", external_reference = intento.ToString(),
                status = "pending", status_detail = new { code = "PE-3DS01" }, affiliation = new { merchant_name = "PCP SANDBOX" } });
        };
        using var cliente = app.Cliente("cliente");
        var r = await cliente.PostAsJsonAsync($"/api/reservas/{destino}/checkout/clip", new { idOperacion = intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555" });
        r.EnsureSuccessStatusCode();
        Assert.StartsWith($"https://api.example.test/api/webhooks/clip/{intento}?token=", callback);
        Assert.DoesNotContain(callback!, await r.Content.ReadAsStringAsync());
        var token = new Uri(callback!).Query.Split('=')[1];
        Assert.Equal(64, token.Length);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), app.Leer(db => db.IntentosPagoClip.Single().WebhookTokenHash));
    }

    private static MercadoPagoApiTests.AppPago App() => new(s => {
        s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(new RelojDisponibilidad(DateTimeOffset.UtcNow));
        s.Configure<ClipSandboxOptions>(o => {
            o.Enabled = true; o.CheckoutEnabled = true; o.ApiKey = "test_public"; o.SecretKey = "private-test";
            o.WebhookEnabled = true; o.WebhookUrl = "https://api.example.test/api/webhooks/clip";
        });
        var worker = s.FirstOrDefault(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(ClipWebhookWorker));
        if (worker != null) s.Remove(worker);
    });

    private sealed class Escenario : IDisposable
    {
        public MercadoPagoApiTests.AppPago App { get; } = ClipWebhookTests.App();
        public Guid Intento { get; } = Guid.NewGuid(); public Guid Remoto { get; } = Guid.NewGuid();
        public string? Callback; public bool Aprobado; public bool FallaPost; public bool FallaGet; public int Posts;
        public decimal Importe = 100; public string? Referencia;
        private readonly string tipo; private readonly Guid destino;
        public RelojDisponibilidad Reloj => (RelojDisponibilidad)App.Services.GetRequiredService<TimeProvider>();
        public Escenario(string tipo) {
            this.tipo = tipo; destino = tipo == "reservas" ? App.Reserva(false) : App.Pedido();
            App.Handler.Responder = req => {
                if (req.Method == HttpMethod.Post) {
                    Posts++; using var json = JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
                    if (json.RootElement.TryGetProperty("webhook_url", out var url)) Callback = url.GetString();
                    if (FallaPost) throw new HttpRequestException("Fallo simulado");
                } else if (FallaGet) return new(HttpStatusCode.ServiceUnavailable);
                return MercadoPagoApiTests.AppPago.Json(new { id = Remoto, amount = Importe, currency = "MXN", external_reference = Referencia ?? Intento.ToString(),
                    status = Aprobado ? "approved" : "pending", status_detail = new { code = Aprobado ? "AP-PAI01" : "PE-3DS01" }, affiliation = new { merchant_name = "PCP SANDBOX" } });
            };
        }
        public async Task Iniciar(HttpStatusCode esperado = HttpStatusCode.OK) {
            using var cliente = App.Cliente("cliente");
            Assert.Equal(esperado, (await cliente.PostAsJsonAsync($"/api/{tipo}/{destino}/checkout/clip", new { idOperacion = Intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555" })).StatusCode);
        }
        public async Task<HttpResponseMessage> Notificar(object? body = null) {
            using var publico = App.Cliente(null);
            return await publico.PostAsJsonAsync(new Uri(Callback!).PathAndQuery, body ?? new { id = Remoto, origin = "payments-api", event_type = "UPDATE" });
        }
        public async Task Procesar() {
            using var scope = App.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<ClipWebhookService>().ProcesarAsync(Intento, default);
        }
        public void Dispose() => App.Dispose();
    }
}
