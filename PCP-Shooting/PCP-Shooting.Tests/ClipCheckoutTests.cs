using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClipCheckoutTests
{
    [Fact]
    public async Task ReservaLiberadaImpideCheckoutClipAntesDeContactarProveedor()
    {
        using var app = App();
        var id = app.Reserva(false);
        app.Leer(db =>
        {
            var reserva = db.ReservasWeb.Single();
            reserva.InicioUtc = DateTime.UtcNow.AddHours(1);
            return db.SaveChanges();
        });
        using var cliente = app.Cliente("cliente");
        (await cliente.PostAsync($"/api/reservas/{id}/liberar", null)).EnsureSuccessStatusCode();
        var respuesta = await cliente.PostAsJsonAsync($"/api/reservas/{id}/checkout/clip", Datos(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal(0, app.Handler.Llamadas);
        Assert.Equal(0, app.Leer(db => db.IntentosPagoClip.Count()));
    }

    [Fact]
    public async Task CotizacionCartaqRechazaVersionImporteYEntornoAnterioresAntesDeCobrar()
    {
        using var app = App();
        var reserva = app.Reserva(false);
        using var cliente = app.Cliente("cliente");
        var version = app.Leer(db =>
        {
            var r = db.ReservasWeb.Single();
            r.Total = 70m;
            r.EntornoTarifaCartaq = EntornoClip.Production;
            db.ParticipantesReserva.Single().PrecioUnitarioCartaq = 70m;
            db.SaveChanges();
            return r.VersionBeneficiarios;
        });
        var intento = Guid.NewGuid();
        async Task<HttpStatusCode> Pagar(Guid versionConfirmada, decimal importe)
        {
            using var respuesta = await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new
            {
                idOperacion = intento, cardToken = Guid.NewGuid(), email = "cliente@example.test", telefono = "5555555555",
                versionReserva = versionConfirmada, importeEsperado = importe, entorno = "Sandbox"
            });
            return respuesta.StatusCode;
        }
        Assert.Equal(HttpStatusCode.Conflict, await Pagar(version, 70m));
        app.Leer(db =>
        {
            db.ReservasWeb.Single().EntornoTarifaCartaq = EntornoClip.Sandbox;
            return db.SaveChanges();
        });
        Assert.Equal(HttpStatusCode.Conflict, await Pagar(Guid.NewGuid(), 70m));
        Assert.Equal(HttpStatusCode.Conflict, await Pagar(version, 100m));
        Assert.Equal(0, app.Handler.Llamadas);
        Assert.Equal(0, app.Leer(db => db.IntentosPagoClip.Count()));

        var pagoRemoto = Guid.NewGuid();
        app.Handler.Responder = _ => Respuesta(pagoRemoto, intento, true, 70m);
        Assert.Equal(HttpStatusCode.OK, await Pagar(version, 70m));
        Assert.Equal(70m, app.Leer(db => db.PagosReserva.Single().Importe));
        Assert.Equal(0, app.Leer(db => db.Set<CorreoReservaPagada>().Count()));
    }

    [Theory]
    [InlineData("PCP COMERCIO", true)]
    [InlineData("PCP SANDBOX", false)]
    [InlineData("OTRO COMERCIO", false)]
    public async Task ProduccionExigeComercioConfiguradoYGuardaEntorno(string comercio, bool valido)
    {
        using var app = new MercadoPagoApiTests.AppPago(s => s.Configure<ClipSandboxOptions>(o => {
            o.Enabled = true; o.CheckoutEnabled = true; o.Environment = EntornoClip.Production;
            o.ApiKey = "production-public-placeholder"; o.SecretKey = "private-test"; o.MerchantName = "PCP COMERCIO";
        }));
        var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        app.Handler.Responder = _ => MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 100, currency = "MXN", external_reference = intento.ToString(),
            status = "approved", status_detail = new { code = "AP-PAI01" }, affiliation = new { merchant_name = comercio } });
        using var cliente = app.Cliente("cliente");
        var response = await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new {
            idOperacion = intento, cardToken = Guid.NewGuid(), email = "cliente@example.test", telefono = "5555555555", entorno = "Production"
        });
        Assert.Equal(valido ? HttpStatusCode.OK : HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(EntornoClip.Production, app.Leer(db => db.IntentosPagoClip.Single().Entorno));
        Assert.Equal(valido, app.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc != null));
        if (valido)
            (await cliente.GetAsync($"/api/pagos/clip/{intento}")).EnsureSuccessStatusCode();
        Assert.Equal(valido ? 1 : 0, app.Leer(db => db.Set<CorreoReservaPagada>().Count(c => c.Id == reserva)));
    }

    [Fact]
    public async Task NuncaConsultaUnIntentoConCredencialesDeOtroEntorno()
    {
        using var app = App(); var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        app.Handler.Responder = _ => Respuesta(remoto, intento, false);
        using var cliente = app.Cliente("cliente");
        (await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", Datos(intento))).EnsureSuccessStatusCode();
        app.Leer(db => { db.IntentosPagoClip.Single().Entorno = EntornoClip.Production; return db.SaveChanges(); });
        var llamadas = app.Handler.Llamadas;
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.GetAsync($"/api/pagos/clip/{intento}")).StatusCode);
        Assert.Equal(llamadas, app.Handler.Llamadas);
    }

    [Fact]
    public async Task EntornoEquivocadoNoCreaIntentosNiContactaProveedor()
    {
        using var app = App(); var reserva = app.Reserva(false); using var cliente = app.Cliente("cliente");
        var response = await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new {
            idOperacion = Guid.NewGuid(), cardToken = Guid.NewGuid(), email = "cliente@example.test", telefono = "5555555555", entorno = "Production"
        });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(0, app.Handler.Llamadas);
        Assert.Equal(0, app.Leer(db => db.IntentosPagoClip.Count()));
    }

    private static MercadoPagoApiTests.AppPago App() => new(s => s.Configure<ClipSandboxOptions>(o => {
        o.Enabled = true; o.CheckoutEnabled = true; o.ApiKey = "test_public"; o.SecretKey = "private-test";
    }));
    private static object Datos(Guid id) => new { idOperacion = id, cardToken = "44b42d92-2d3c-427b-8e58-ac6b8260de21", email = "cliente@example.test", telefono = "5555555555" };

    [Fact]
    public async Task RechazoPermiteOtroIntentoYElAnteriorNoSobrescribeElActual()
    {
        using var app = App(); var reserva = app.Reserva(false); var primero = Guid.NewGuid(); var segundo = Guid.NewGuid();
        var current = primero; var remoto = Guid.NewGuid(); var posts = 0;
        app.Handler.Responder = req => {
            if (req.Method == HttpMethod.Post) { posts++; current = JsonDocument.Parse(req.Content!.ReadAsStringAsync().Result).RootElement.GetProperty("external_reference").GetGuid(); remoto = Guid.NewGuid(); }
            return current == primero ? MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 100, currency = "MXN", external_reference = current.ToString(),
                status = "rejected", status_detail = new { code = "RE-ISS01" }, affiliation = new { merchant_name = "PCP SANDBOX" } }) : Respuesta(remoto, current, true);
        };
        using var cliente = app.Cliente("cliente"); var ruta = $"/api/reservas/{reserva}/checkout/clip";
        (await cliente.PostAsJsonAsync(ruta, Datos(primero))).EnsureSuccessStatusCode();
        (await cliente.PostAsJsonAsync(ruta, Datos(segundo))).EnsureSuccessStatusCode();
        (await cliente.PostAsJsonAsync(ruta, Datos(primero))).EnsureSuccessStatusCode();
        Assert.Equal(2, posts); Assert.NotNull(app.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
        var actual = await cliente.GetFromJsonAsync<JsonElement>(ruta); Assert.Equal(segundo, actual.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task ConsultarEsPrivadoYUnFalloRemotoNoBloqueaLaRotacion()
    {
        using var app = App(); var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        app.Handler.Responder = _ => Respuesta(remoto, intento, false);
        using var cliente = app.Cliente("cliente"); using var ajeno = app.Cliente("admin"); using var publico = app.Cliente(null);
        (await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", Datos(intento))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await ajeno.GetAsync($"/api/pagos/clip/{intento}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await publico.GetAsync($"/api/pagos/clip/{intento}")).StatusCode);
        app.Leer(db => { db.IntentosPagoClip.Single().UltimaConsultaEnUtc = DateTime.UtcNow.AddHours(-1); return db.SaveChanges(); });
        app.Handler.Responder = _ => new(HttpStatusCode.ServiceUnavailable);
        Assert.Equal(HttpStatusCode.BadGateway, (await cliente.GetAsync($"/api/pagos/clip/{intento}")).StatusCode);
        Assert.True(app.Leer(db => db.IntentosPagoClip.Single().UltimaConsultaEnUtc) > DateTime.UtcNow.AddMinutes(-1));
    }

    [Theory]
    [InlineData("reservas")]
    [InlineData("pedidos")]
    public async Task PagoVerificadoConfirmaDestinoUnaSolaVez(string tipo)
    {
        using var app = App(); var destino = tipo == "reservas" ? app.Reserva(false) : app.Pedido();
        var intento = Guid.NewGuid(); var remoto = Guid.NewGuid(); var aprobado = false; var post = 0;
        app.Handler.Responder = req => {
            if (req.Method == HttpMethod.Post) {
                post++; var payload = JsonDocument.Parse(req.Content!.ReadAsStringAsync().Result).RootElement;
                Assert.Equal(100, payload.GetProperty("amount").GetDecimal());
                Assert.Equal(intento.ToString(), payload.GetProperty("external_reference").GetString());
            }
            return Respuesta(remoto, intento, aprobado);
        };
        using var cliente = app.Cliente("cliente"); using var admin = app.Cliente("admin");
        var ruta = $"/api/{tipo}/{destino}/checkout/clip";
        (await cliente.PostAsJsonAsync(ruta, Datos(intento))).EnsureSuccessStatusCode();
        (await cliente.PostAsJsonAsync(ruta, Datos(intento))).EnsureSuccessStatusCode(); Assert.Equal(1, post);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsync($"/api/{tipo}/{destino}/checkout", null)).StatusCode);
        if (tipo == "pedidos") {
            var pago = app.Leer(db => db.Pagos.Single().Id);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/pagos/{pago}/confirmacion", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsync($"/api/pedidos/{destino}/cancelacion", null)).StatusCode);
        }
        aprobado = true;
        for (var i = 0; i < 2; i++) (await cliente.GetAsync($"/api/pagos/clip/{intento}")).EnsureSuccessStatusCode();
        Assert.Equal(1, post);
        if (tipo == "reservas") Assert.NotNull(app.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
        else {
            Assert.Equal(EstadoPedido.Pagado, app.Leer(db => db.Pedidos.Single().Estado));
            Assert.Equal(1, app.Leer(db => db.MovimientosInventario.Count(m => m.Tipo == TipoMovimientoInventario.Salida)));
        }
    }

    [Theory]
    [InlineData(99, "MXN", false)]
    [InlineData(100, "USD", false)]
    [InlineData(100, "MXN", true)]
    public async Task NoAcreditaUnPagoConImporteMonedaOReferenciaAjena(decimal importe, string moneda, bool ajena)
    {
        using var app = App(); var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        app.Handler.Responder = req => Respuesta(remoto, ajena ? Guid.NewGuid() : intento, true, importe, moneda);
        using var cliente = app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.BadGateway, (await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", Datos(intento))).StatusCode);
        Assert.Null(app.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
    }

    [Fact]
    public async Task TimeoutNoVuelveACobrarYPermiteRecuperarConReferenciaVerificada()
    {
        using var app = App(); var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        app.Handler.Responder = _ => throw new HttpRequestException("secreto-no-imprimir");
        using var cliente = app.Cliente("cliente"); using var admin = app.Cliente("admin");
        var ruta = $"/api/reservas/{reserva}/checkout/clip";
        Assert.Equal(HttpStatusCode.BadGateway, (await cliente.PostAsJsonAsync(ruta, Datos(intento))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, Datos(Guid.NewGuid()))).StatusCode);
        Assert.Equal(1, app.Handler.Llamadas);
        app.Handler.Responder = _ => Respuesta(remoto, intento, true);
        (await admin.PostAsJsonAsync($"/api/administracion/clip/intentos/{intento}/recuperacion", new { paymentId = remoto })).EnsureSuccessStatusCode();
        Assert.NotNull(app.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
    }

    [Fact]
    public async Task ReservaVencidaYDestinoAjenoNoContactanClip()
    {
        using var app = App(); var reserva = app.Reserva(false);
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", Datos(Guid.NewGuid()))).StatusCode);
        app.Leer(db => { db.ReservasWeb.Single().VencePagoEnUtc = DateTime.UtcNow.AddMinutes(-1); return db.SaveChanges(); });
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", Datos(Guid.NewGuid()))).StatusCode);
        Assert.Equal(0, app.Handler.Llamadas);
    }

    private static HttpResponseMessage Respuesta(Guid id, Guid referencia, bool aprobado, decimal importe = 100, string moneda = "MXN") => MercadoPagoApiTests.AppPago.Json(new {
        id, external_reference = referencia.ToString(), amount = importe, currency = moneda,
        status = aprobado ? "approved" : "pending", status_detail = new { code = aprobado ? "AP-PAI01" : "PE-3DS01" },
        affiliation = new { merchant_name = "PCP SANDBOX" }, pending_action = new { type = "open_modal", url = "https://3ds.payclip.com?transaction=test" }
    });
}
