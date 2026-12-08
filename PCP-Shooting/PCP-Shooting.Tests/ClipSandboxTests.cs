using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Domain.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClipSandboxTests
{
    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("cliente", HttpStatusCode.Forbidden)]
    [InlineData("recepcion", HttpStatusCode.Forbidden)]
    public async Task SoloAdministradorPuedeConsultar(string? rol, HttpStatusCode esperado)
    {
        using var app = new ContenidoImagenesApiTests.App();
        using var cliente = app.Cliente(rol);
        Assert.Equal(esperado, (await cliente.GetAsync($"/api/administracion/clip-sandbox/pagos/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task DeshabilitadoNoContactaProveedor()
    {
        using var app = new ContenidoImagenesApiTests.App(configurar: s => s.Configure<ClipSandboxOptions>(o => o.Enabled = false)); using var admin = app.Cliente("admin");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/administracion/clip-sandbox/pagos/{Guid.NewGuid()}")).StatusCode);
    }

    [Theory]
    [InlineData("ATRAC SANDBOX", "approved", "AP-PAI01", true)]
    [InlineData("ATRAC SANDBOX", "pending", "PE-3DS01", false)]
    [InlineData("ATRAC SANDBOX", "authorized", "AU-01", false)]
    [InlineData("ATRAC REAL", "approved", "AP-PAI01", false)]
    public async Task ConsultaRedactaDatosYNoConfundeAutorizadoConPagado(string comercio, string estado, string codigo, bool aprobado)
    {
        var id = Guid.NewGuid(); var handler = new Handler(id, comercio, estado, codigo);
        using var app = new ContenidoImagenesApiTests.App(configurar: s => {
            s.Configure<ClipSandboxOptions>(o => { o.Enabled = true; o.ApiKey = "test_public"; o.SecretKey = "private-test-secret"; });
            s.AddHttpClient("ClipSandbox").ConfigurePrimaryHttpMessageHandler(() => handler);
        });
        using var admin = app.Cliente("admin"); var respuesta = await admin.GetAsync($"/api/administracion/clip-sandbox/pagos/{id}");
        if (!comercio.EndsWith("SANDBOX")) { Assert.Equal(HttpStatusCode.BadGateway, respuesta.StatusCode); return; }
        respuesta.EnsureSuccessStatusCode(); var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("sensitive", texto); Assert.DoesNotContain("private-test-secret", texto);
        var json = System.Text.Json.JsonDocument.Parse(texto).RootElement;
        Assert.Equal(aprobado, json.GetProperty("aprobado").GetBoolean());
        Assert.Equal("Basic", handler.AuthScheme);
    }

    private sealed class Handler(Guid id, string comercio, string estado, string codigo) : HttpMessageHandler
    {
        public string? AuthScheme;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            AuthScheme = request.Headers.Authorization?.Scheme;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"https://api.payclip.com/payments/{id}", request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new {
                id, amount = 100, currency = "MXN", status = estado, status_detail = new { code = codigo },
                affiliation = new { merchant_name = comercio }, customer = new { email = "sensitive" },
                payment_method = new { token = "sensitive" },
                pending_action = new { type = "open_modal", url = "https://3ds.payclip.com?transaction=test" }
            }) });
        }
    }
}
