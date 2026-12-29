using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class PrepagoAlimentosTests
{
    private const string Web = "/api/ordenes-alimentos";
    private const string Panel = "/api/administracion/ordenes-alimentos";
    private readonly RelojDisponibilidad reloj = new(DateTimeOffset.UtcNow);
    private readonly MercadoPagoApiTests.PagoHandler handler = new();

    private ContenidoImagenesApiTests.App App() => new(true, services =>
    {
        services.AddSingleton<TimeProvider>(reloj);
        services.PostConfigure<OrdenesAlimentosOptions>(o => o.PagoEnLinea = true);
        services.PostConfigure<ClipSandboxOptions>(o =>
        {
            o.Environment = EntornoClip.Sandbox;
            o.Enabled = o.CheckoutEnabled = true;
            o.WebhookEnabled = o.ConciliacionEnabled = false;
            o.ApiKey = "test_public";
            o.SecretKey = "private-test";
        });
        services.AddHttpClient("ClipSandbox").ConfigurePrimaryHttpMessageHandler(() => handler);
    });

    private static async Task<JsonElement> Leer(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static object Datos(Guid productoId) => new
    {
        idOperacion = Guid.NewGuid(), nombreRecogida = "Cliente", partidas = new[] { new { productoId, cantidad = 1 } }
    };

    private static object Pago(Guid idOperacion, Guid versionOrden, decimal importeEsperado = 25) => new
    {
        idOperacion, versionOrden, importeEsperado, cardToken = Guid.NewGuid().ToString(),
        email = "cliente@example.test", telefono = "5555555555"
    };

    private static async Task<int> Liberar(ContenidoImagenesApiTests.App app)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<VencimientosAlimentos>().LiberarAsync(default);
    }

    [Fact]
    public async Task ClipConfirmaUnaSolaVezInclusoDespuesDelPlazo()
    {
        using var app = App();
        using var cliente = app.Cliente("cliente");
        using var admin = app.Cliente("admin");
        Assert.True((await cliente.GetFromJsonAsync<JsonElement>(Web + "/estado")).GetProperty("pagoEnLinea").GetBoolean());
        var orden = await Leer(await cliente.PostAsJsonAsync(Web, Datos(await OrdenesAlimentosApiTests.Producto(app))));
        var id = orden.GetProperty("id").GetGuid();
        var version = orden.GetProperty("version").GetGuid();
        Assert.Equal("PendientePago", orden.GetProperty("estado").GetString());
        Assert.Equal(reloj.Ahora.UtcDateTime.AddMinutes(10), orden.GetProperty("vencePagoEnUtc").GetDateTime());
        var ruta = $"{Web}/{id}/checkout/clip";
        var intento = Guid.NewGuid();
        var pago = Pago(intento, version);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Panel}/{id}/estado",
            new { idOperacion = Guid.NewGuid(), version, estado = "EnPreparacion" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Panel}/{id}/cobro",
            new { idOperacion = Guid.NewGuid(), version, metodo = "Tarjeta", referencia = "T-1", importe = 25 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync(ruta, pago)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, Pago(intento, version, 24))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, Pago(intento, Guid.NewGuid()))).StatusCode);
        Assert.Equal(0, handler.Llamadas);
        var remoto = Guid.NewGuid();
        var aprobado = false;
        var posts = 0;
        handler.Responder = request =>
        {
            if (request.Method == HttpMethod.Post) posts++;
            return MercadoPagoApiTests.AppPago.Json(new
            {
                id = remoto, external_reference = intento, amount = 25, currency = "MXN",
                status = aprobado ? "approved" : "pending", status_detail = new { code = aprobado ? "AP-PAI01" : "PE-3DS01" },
                affiliation = new { merchant_name = "PCP SANDBOX" }
            });
        };
        Assert.False((await Leer(await cliente.PostAsJsonAsync(ruta, pago))).GetProperty("aplicado").GetBoolean());
        reloj.Ahora = reloj.Ahora.AddMinutes(11);
        Assert.Equal(0, await Liberar(app));
        aprobado = true;
        Assert.True((await cliente.GetFromJsonAsync<JsonElement>(ruta)).GetProperty("aplicado").GetBoolean());
        await Leer(await cliente.PostAsJsonAsync(ruta, pago));
        Assert.Equal(1, posts);
        var recibida = await cliente.GetFromJsonAsync<JsonElement>($"{Web}/{id}");
        Assert.Equal("Recibido", recibida.GetProperty("estado").GetString());
        Assert.Equal("Confirmado", recibida.GetProperty("estadoPago").GetString());
        await Leer(await admin.PostAsJsonAsync($"{Panel}/{id}/estado", new
            { idOperacion = Guid.NewGuid(), version = recibida.GetProperty("version"), estado = "EnPreparacion" }));
        var ingresos = await admin.GetFromJsonAsync<JsonElement>("/api/reportes/ingresos");
        Assert.Equal(25, ingresos.GetProperty("importeSandbox").GetDecimal());
        Assert.Equal(0, ingresos.GetProperty("importeConfirmado").GetDecimal());
    }

    [Theory]
    [InlineData("sin-intento")]
    [InlineData("rejected")]
    [InlineData("ambiguo")]
    public async Task SoloLiberaSinPosibleCargo(string estado)
    {
        using var app = App();
        using var cliente = app.Cliente("cliente");
        var producto = await OrdenesAlimentosApiTests.Producto(app);
        var orden = await Leer(await cliente.PostAsJsonAsync(Web, Datos(producto)));
        var ruta = $"{Web}/{orden.GetProperty("id").GetGuid()}";
        var intento = Guid.NewGuid();
        var remoto = Guid.NewGuid();
        var pago = Pago(intento, orden.GetProperty("version").GetGuid());
        handler.Responder = _ => estado == "ambiguo" ? throw new HttpRequestException() :
            MercadoPagoApiTests.AppPago.Json(new { id = remoto, external_reference = intento, amount = 25, currency = "MXN",
                status = estado, status_detail = new { code = "RE-ISS01" }, affiliation = new { merchant_name = "PCP SANDBOX" } });
        if (estado != "sin-intento")
            Assert.Equal(estado == "ambiguo" ? HttpStatusCode.BadGateway : HttpStatusCode.OK,
                (await cliente.PostAsJsonAsync(ruta + "/checkout/clip", pago)).StatusCode);
        reloj.Ahora = reloj.Ahora.AddMinutes(10);
        var protegido = estado == "ambiguo";
        Assert.Equal(protegido ? 0 : 1, await Liberar(app));
        Assert.Equal(0, await Liberar(app));
        var actual = await cliente.GetFromJsonAsync<JsonElement>(ruta);
        Assert.Equal(protegido ? "PendientePago" : "Vencida", actual.GetProperty("estado").GetString());
        Assert.Equal(protegido ? HttpStatusCode.Conflict : HttpStatusCode.OK, (await cliente.PostAsJsonAsync(Web, Datos(producto))).StatusCode);
    }

    [Fact]
    public async Task MostradorCobraSoloTarjetaAntesDePreparar()
    {
        using var app = App();
        using var admin = app.Cliente("admin");
        var orden = await Leer(await admin.PostAsJsonAsync(Panel, Datos(await OrdenesAlimentosApiTests.Producto(app))));
        var ruta = $"{Panel}/{orden.GetProperty("id").GetGuid()}";
        var version = orden.GetProperty("version").GetGuid();
        var datos = new { idOperacion = Guid.NewGuid(), version, metodo = "Transferencia", referencia = "T-1", importe = 25 };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(ruta + "/cobro", datos)).StatusCode);
        var cobro = await Leer(await admin.PostAsJsonAsync(ruta + "/cobro", datos with { metodo = "Tarjeta" }));
        Assert.Equal("Recibido", cobro.GetProperty("estado").GetString());
        Assert.Equal("Confirmado", cobro.GetProperty("estadoPago").GetString());
        Assert.Equal(0, handler.Llamadas);
    }
}
