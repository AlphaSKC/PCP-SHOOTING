using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class CorreoReservaTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ReintentaConElMismoCuerpoYSuspendeSiVenceOElTitularCambiaDeCorreo(bool vencer, bool cambiarCorreo)
    {
        var reloj = new RelojDisponibilidad(DateTimeOffset.UtcNow);
        var cuentas = new CuentasPrueba();
        using var app = new MercadoPagoApiTests.AppPago(s =>
        {
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(reloj);
            s.RemoveAll<ISupabaseUsuariosPersistence>();
            s.AddSingleton<ISupabaseUsuariosPersistence>(cuentas);
            s.Configure<CorreoReservaOptions>(c =>
            {
                c.Habilitado = c.ModoPruebas = false;
                c.ApiKey = "clave-de-prueba";
                c.SitioUrl = "https://club.example.test";
            });
        });
        var id = app.Reserva(false);
        app.Leer(db =>
        {
            db.ConfiguracionAvisos.Single().NotifyEmail = "avisos@example.test";
            db.ReservasWeb.Single().Fecha = new(2026, 12, 22);
            db.ReservasWeb.Single().Hora = new(13, 30);
            db.ReservasWeb.Single().PagoConfirmadoEnUtc = reloj.Ahora.UtcDateTime;
            db.Add(new CorreoReservaPagada { Id = id, Version = Guid.NewGuid(), CreadoEnUtc = reloj.Ahora.UtcDateTime,
                ProximoIntentoEnUtc = reloj.Ahora.UtcDateTime });
            return db.SaveChanges();
        });
        var solicitudes = new List<(string Clave, string Cuerpo)>();
        app.Handler.Responder = request =>
        {
            Assert.Equal("https://api.resend.com/emails", request.RequestUri!.AbsoluteUri);
            solicitudes.Add((request.Headers.GetValues("Idempotency-Key").Single(), request.Content!.ReadAsStringAsync().GetAwaiter().GetResult()));
            return solicitudes.Count == 1 ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : MercadoPagoApiTests.AppPago.Json(new { id = Guid.NewGuid() });
        };
        var configuracion = app.Services.GetRequiredService<IOptions<CorreoReservaOptions>>().Value;
        async Task Ciclo()
        {
            using var scope = app.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<CorreoReservaService>().EjecutarCicloAsync(default);
        }
        await Ciclo();
        Assert.Empty(solicitudes);
        configuracion.Habilitado = true;
        configuracion.SitioUrl = "https://localhost:3000";
        await Ciclo();
        Assert.Empty(solicitudes);
        configuracion.SitioUrl = "https://club.example.test";
        configuracion.ModoPruebas = true;
        configuracion.DestinatarioPruebas = "pruebas@example.test";
        await Ciclo();
        Assert.Empty(solicitudes);
        configuracion.ModoPruebas = false;
        await Ciclo();
        Assert.Single(solicitudes);
        Assert.Null(app.Leer(db => db.Set<CorreoReservaPagada>().Single().Resultado));
        using var json = JsonDocument.Parse(solicitudes[0].Cuerpo);
        Assert.Equal("cliente@example.test", json.RootElement.GetProperty("to")[0].GetString());
        Assert.Contains($"https://club.example.test/reservar/confirmacion/{id:D}", json.RootElement.GetProperty("text").GetString());
        Assert.DoesNotContain("[PRUEBA]", json.RootElement.GetProperty("subject").GetString());
        var html = json.RootElement.GetProperty("html").GetString();
        Assert.Contains("Ver mi reservación", html);
        Assert.Contains("Pago confirmado", html);
        Assert.DoesNotContain("[PRUEBA]", html);
        Assert.DoesNotContain("[[", html);
        Assert.Contains("13:30", json.RootElement.GetProperty("text").GetString());
        await Ciclo();
        Assert.Single(solicitudes);
        configuracion.SitioUrl = "https://otro.example.test";
        if (cambiarCorreo) cuentas.Correo = "otro@example.test";
        reloj.Ahora = reloj.Ahora.AddMinutes(vencer ? 24 * 60 : 3);
        await Ciclo();
        await Ciclo();
        Assert.Equal(vencer || cambiarCorreo ? 1 : 2, solicitudes.Count);
        if (!vencer && !cambiarCorreo) Assert.Equal(solicitudes[0], solicitudes[1]);
        var correo = app.Leer(db => db.Set<CorreoReservaPagada>().Single());
        var resultado = vencer ? ResultadoCorreoReserva.Vencido : cambiarCorreo
            ? ResultadoCorreoReserva.SinDestinatario : ResultadoCorreoReserva.Aceptado;
        Assert.Equal(resultado, correo.Resultado);
        Assert.Null(correo.MensajeJson);
    }

    private sealed class CuentasPrueba : ISupabaseUsuariosPersistence
    {
        public string Correo { get; set; } = "cliente@example.test";
        public Task<string?> ConsultarCorreoAsync(Guid id, CancellationToken ct) => Task.FromResult<string?>(Correo);
        public Task<Guid?> BuscarCuentaConfirmadaAsync(string correo, CancellationToken ct) => Task.FromResult<Guid?>(PerfilesFactory.ClienteId);
        public Task<IReadOnlyDictionary<Guid, string>> ConsultarCorreosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());
    }
}
