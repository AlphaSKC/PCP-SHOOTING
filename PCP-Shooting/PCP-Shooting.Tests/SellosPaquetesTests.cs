using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Persistence;
using Microsoft.Extensions.Options;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class SellosPaquetesTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ConsultasExponenBanderasDePremiosYCanjesSinAlterarSaldo(bool premios, bool canjes)
    {
        using var app=App(true);var (_,persona)=Reserva(app,1);var menor=Guid.NewGuid();
        app.Leer(db=>{db.Set<ClientePersona>().Add(new ClientePersona {Id=menor,NumeroCliente="695184237",TutorUsuarioId=PerfilesFactory.ClienteId,NombreMenor="Menor",Nacimiento=new(2014,1,1),CreadoEnUtc=DateTime.UtcNow});return db.SaveChanges();});
        var cfg=app.Services.GetRequiredService<IOptions<SellosPaquetesOptions>>().Value;cfg.PremiosHabilitados=premios;cfg.CanjesHabilitados=canjes;
        using var cliente=app.Cliente("cliente");using var recepcion=app.Cliente("recepcion");
        foreach(var (http,ruta) in new[] {(cliente,"/api/fidelidad/paquetes/yo"),(cliente,$"/api/fidelidad/paquetes/menores/{menor}"),(recepcion,$"/api/administracion/fidelidad/paquetes/clientes/{persona}")}) {
            var body=await http.GetFromJsonAsync<JsonElement>(ruta);
            Assert.Equal(premios,body.GetProperty("premiosHabilitados").GetBoolean());Assert.Equal(canjes,body.GetProperty("canjesHabilitados").GetBoolean());Assert.Equal(0,body.GetProperty("vigentes").GetInt64());
        }
        Assert.Empty(app.Leer(db=>db.Set<PremioPaquete>().ToList()));
        cfg.ModoPaquetes=false;
        var pausado=await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo");
        Assert.False(pausado.GetProperty("premiosHabilitados").GetBoolean());Assert.False(pausado.GetProperty("canjesHabilitados").GetBoolean());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActivarProgramaNoBloqueaConfirmacionDeUnPagoIniciadoSinBeneficiarios(bool rechazado)
    {
        using var app = App(false); var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        var aprobado = false;
        app.Handler.Responder = _ => MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 100, currency = "MXN", external_reference = intento.ToString(),
            status = aprobado ? "approved" : rechazado ? "rejected" : "pending", status_detail = new { code = aprobado ? "AP-PAI01" : rechazado ? "RE-DEC01" : "PE-3DS01" }, affiliation = new { merchant_name = "PCP SANDBOX" } });
        using var cliente = app.Cliente("cliente");
        (await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new { idOperacion = intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555" })).EnsureSuccessStatusCode();
        var options = app.Services.GetRequiredService<IOptions<SellosPaquetesOptions>>().Value;
        options.ModoPaquetes = true; options.Habilitado = true; aprobado = true;
        if (rechazado) {
            intento = Guid.NewGuid(); remoto = Guid.NewGuid();
            (await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new { idOperacion = intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555" })).EnsureSuccessStatusCode();
        }
        (await cliente.GetAsync($"/api/pagos/clip/{intento}")).EnsureSuccessStatusCode();
        Assert.Equal(EstadoPago.Confirmado, app.Leer(db => db.PagosReserva.Single().Estado));
        Assert.Empty(app.Leer(db => db.Set<LoteSellosPaquete>().ToList()));
    }
    [Theory]
    [InlineData(false, 500)]
    [InlineData(true, 440)]
    public async Task CadaBeneficiarioIncluidoElMenorRecibeSoloSusPropiasUnidades(bool tarifaCartaq, int total)
    {
        using var app = App(true); var (id, _) = Reserva(app, 3); var menor = Guid.NewGuid();
        app.Leer(db => {
            db.Set<ClientePersona>().Add(new ClientePersona { Id = menor, NumeroCliente = "695184237", TutorUsuarioId = PerfilesFactory.ClienteId,
                NombreMenor = "Menor", Nacimiento = new(2014,1,1), CreadoEnUtc = DateTime.UtcNow });
            var linea = db.LineasTiro.First(l => l.Id != db.ParticipantesReserva.Single().LineaId).Id;
            db.ParticipantesReserva.Add(new ParticipanteReserva { Id = Guid.NewGuid(), ReservaId = id, LineaId = linea, Nombre = "Menor", Nacimiento = new(2014,1,1),
                ClientePersonaId = menor, NumeroCliente = "695184237", CantidadPaquetes = 2, PrecioUnitarioCartaq = tarifaCartaq ? 70m : null });
            var r = db.ReservasWeb.Single(); r.Total = total; r.PagoConfirmadoEnUtc = DateTime.UtcNow;
            if (tarifaCartaq) r.EntornoTarifaCartaq = EntornoClip.Production;
            db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = id, Importe = total, Estado = EstadoPago.Confirmado,
                ConfirmadoEnUtc = r.PagoConfirmadoEnUtc, EsPrueba = false, AcreditaSellosPaquetes = true }); return db.SaveChanges();
        });
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{app.Leer(db => db.PagosReserva.Single().Id)}/conciliacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(3, (await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo")).GetProperty("vigentes").GetInt64());
        Assert.Equal(2, (await cliente.GetFromJsonAsync<JsonElement>($"/api/fidelidad/paquetes/menores/{menor}")).GetProperty("vigentes").GetInt64());
        Assert.Equal(2, app.Leer(db => db.Set<LoteSellosPaquete>().Count()));
    }
    [Fact]
    public async Task VencimientoIndividualUsaSeisMesesLocalesYNoBorraHistorial()
    {
        var obtenido = DateTimeOffset.Parse("2026-08-31T04:30:00Z"); // 30 de agosto, 23:30 en el club.
        var reloj = new RelojDisponibilidad(obtenido.AddMinutes(1));
        using var app = App(true, inicio: obtenido.AddMinutes(-1), reloj: reloj); var (reserva, _) = Reserva(app, 3);
        Guid pago = Guid.NewGuid(); app.Leer(db => { db.ReservasWeb.Single().PagoConfirmadoEnUtc = obtenido.UtcDateTime;
            db.PagosReserva.Add(new PagoReserva { Id = pago, ReservaId = reserva, Importe = 300, Estado = EstadoPago.Confirmado, ConfirmadoEnUtc = obtenido.UtcDateTime, EsPrueba = false, AcreditaSellosPaquetes = true }); return db.SaveChanges(); });
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        var vence = DateTimeOffset.Parse("2027-03-01T04:30:00Z"); // 28 de febrero, 23:30 local.
        Assert.Equal(vence.UtcDateTime, app.Leer(db => db.Set<LoteSellosPaquete>().Single().VenceEnUtc));
        reloj.Ahora = vence.AddTicks(-1);
        Assert.Equal(3, (await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo")).GetProperty("vigentes").GetInt64());
        reloj.Ahora = vence;
        var saldo = await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo");
        Assert.Equal(0, saldo.GetProperty("vigentes").GetInt64()); Assert.Equal(3, saldo.GetProperty("vencidos").GetInt64());
        Assert.Equal(1, saldo.GetProperty("historial").GetProperty("total").GetInt32());
        Assert.Equal(1, app.Leer(db => db.Set<LoteSellosPaquete>().Count()));
    }

    [Fact]
    public async Task ModoPaquetesImpideSellosQrYCanjesAntiguosInclusoSiSePausaLaAcreditacion()
    {
        using var app = App(true); var (id, _) = Reserva(app, 1);
        app.Leer(db => { db.Set<ConfiguracionFidelidad>().Single().Activa = true; return db.SaveChanges(); });
        app.Services.GetRequiredService<IOptions<SellosPaquetesOptions>>().Value.Habilitado = false;
        using var scope = app.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        var r = db.ReservasWeb.Single(); r.EstadoAsistencia = EstadoAsistenciaReserva.Utilizada; r.LlegadaConQr = true;
        await scope.ServiceProvider.GetRequiredService<IFidelidadService>().RegistrarVisitaAsync(PerfilesFactory.AdminId, r, default);
        Assert.Empty(db.Set<MovimientoFidelidad>());
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        Assert.False((await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/yo")).GetProperty("activa").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"/api/administracion/fidelidad/clientes/{PerfilesFactory.ClienteId}/ajustes",
            new { idOperacion = Guid.NewGuid(), cambio = 1, motivo = "Prueba interna" })).StatusCode);
    }

    [Fact]
    public async Task CuandoElProgramaEstaActivoExigeBeneficiariosAntesDeCobrar()
    {
        using var app = App(true); var reserva = app.Reserva(false); using var cliente = app.Cliente("cliente");
        var response = await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new { idOperacion = Guid.NewGuid(), cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(0, app.Handler.Llamadas);
    }
    [Theory]
    [InlineData("clip")]
    [InlineData("mercadopago")]
    public async Task PagoCompletoAcreditaUnidadesAlBeneficiarioSinRepetir(string proveedor)
    {
        using var app = App(true); var (reserva, persona) = Reserva(app, 3); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
        app.Handler.Responder = req => proveedor == "clip" ? MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 300, currency = "MXN", external_reference = intento.ToString(),
            status = "approved", status_detail = new { code = "AP-PAI01" }, affiliation = new { merchant_name = "PCP SANDBOX" } })
            : req.RequestUri!.AbsolutePath.EndsWith("preferences") ? MercadoPagoApiTests.AppPago.Json(new { id = "pref", sandbox_init_point = "https://sandbox.example.test" })
            : MercadoPagoApiTests.AppPago.Json(new { id = 123, external_reference = "reserva:" + reserva, status = "approved", transaction_amount = 300, currency_id = "MXN" });
        using var c = app.Cliente("cliente");
        var version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios);
        if (proveedor == "clip") {
            (await c.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new { idOperacion = intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555", importeEsperado = 300, versionReserva = version })).EnsureSuccessStatusCode();
            (await c.GetAsync($"/api/pagos/clip/{intento}")).EnsureSuccessStatusCode();
        } else {
            (await c.PostAsync($"/api/reservas/{reserva}/checkout?importeEsperado=300&versionReserva={version}", null)).EnsureSuccessStatusCode();
            using var publico = app.Cliente(null);
            (await MercadoPagoApiTests.AppPago.Notificar(publico)).EnsureSuccessStatusCode();
            (await MercadoPagoApiTests.AppPago.Notificar(publico)).EnsureSuccessStatusCode();
        }
        var saldo = await c.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo");
        Assert.Equal(3, saldo.GetProperty("vigentes").GetInt64());
        Assert.Equal(persona, saldo.GetProperty("clientePersonaId").GetGuid());
        Assert.Equal(1, app.Leer(db => db.Set<LoteSellosPaquete>().Count()));
        Assert.Equal(0, app.Leer(db => db.Set<MovimientoFidelidad>().Count()));
    }

    [Fact]
    public async Task ModoApagadoNoEscribeYSandboxNoCuentaPorDefecto()
    {
        foreach (var habilitado in new[] { false, true }) {
            using var app = App(habilitado, permitirSandbox: false); var (id, _) = Reserva(app, 1); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
            app.Handler.Responder = _ => MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 100, currency = "MXN", external_reference = intento.ToString(),
                status = "approved", status_detail = new { code = "AP-PAI01" }, affiliation = new { merchant_name = "PCP SANDBOX" } });
            using var c = app.Cliente("cliente");
            (await c.PostAsJsonAsync($"/api/reservas/{id}/checkout/clip", new { idOperacion = intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555", importeEsperado = 100,
                versionReserva = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios) })).EnsureSuccessStatusCode();
            Assert.Equal(0, app.Leer(db => db.Set<LoteSellosPaquete>().Count()));
        }
    }

    [Fact]
    public async Task NoAcreditaPagoAnteriorAlLanzamiento()
    {
        using var app = App(true, inicio: DateTimeOffset.UtcNow.AddDays(1)); var (id, _) = Reserva(app, 1);
        app.Leer(db => { var r = db.ReservasWeb.Single(); var fecha = DateTime.UtcNow; r.PagoConfirmadoEnUtc = fecha;
            db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = id, Importe = 100, Estado = EstadoPago.Confirmado, ConfirmadoEnUtc = fecha, EsPrueba = false, AcreditaSellosPaquetes = true }); return db.SaveChanges(); });
        using var admin = app.Cliente("admin"); var pago = app.Leer(db => db.PagosReserva.Single().Id);
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(0, app.Leer(db => db.Set<LoteSellosPaquete>().Count()));
    }

    [Fact]
    public async Task TutorVeSellosDelMenorPeroOtroClienteNo()
    {
        using var app = App(true); var (_, _) = Reserva(app, 1);
        var menor = Guid.NewGuid(); app.Leer(db => { db.Set<ClientePersona>().Add(new ClientePersona { Id = menor, NumeroCliente = "695184237", TutorUsuarioId = PerfilesFactory.ClienteId,
            NombreMenor = "Menor", Nacimiento = new(2014,1,1), CreadoEnUtc = DateTime.UtcNow }); return db.SaveChanges(); });
        using var tutor = app.Cliente("cliente"); using var ajeno = app.Cliente("admin");
        Assert.Equal(HttpStatusCode.OK, (await tutor.GetAsync($"/api/fidelidad/paquetes/menores/{menor}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ajeno.GetAsync($"/api/fidelidad/paquetes/menores/{menor}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await tutor.GetAsync($"/api/administracion/fidelidad/paquetes/clientes/{menor}")).StatusCode);
    }

    private static MercadoPagoApiTests.AppPago App(bool habilitado, bool permitirSandbox = true, DateTimeOffset? inicio = null, RelojDisponibilidad? reloj = null) => new(s => {
        if (reloj is not null) { s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(reloj); }
        s.Configure<SellosPaquetesOptions>(o => { o.ModoPaquetes = habilitado; o.Habilitado = habilitado; o.InicioUtc = inicio ?? DateTimeOffset.UtcNow.AddHours(-1); o.PermitirSandbox = permitirSandbox; });
        s.Configure<ClipSandboxOptions>(o => { o.Enabled = true; o.CheckoutEnabled = true; o.ApiKey = "test_public"; o.SecretKey = "private-test"; });
    });
    private static (Guid Reserva, Guid Persona) Reserva(MercadoPagoApiTests.AppPago app, int unidades)
    {
        var id = app.Reserva(false); var persona = Guid.NewGuid();
        app.Leer(db => { db.Set<ClientePersona>().Add(new ClientePersona { Id = persona, UsuarioId = PerfilesFactory.ClienteId, NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = DateTime.UtcNow });
            var r = db.ReservasWeb.Single(); r.Total = 100 * unidades; var p = db.ParticipantesReserva.Single(); p.CantidadPaquetes = unidades; p.ClientePersonaId = persona; p.NumeroCliente = "824716953"; return db.SaveChanges(); });
        return (id, persona);
    }
}
