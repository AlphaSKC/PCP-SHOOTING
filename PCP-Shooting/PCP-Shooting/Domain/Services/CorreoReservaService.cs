using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class CorreoReservaOptions
{
    public bool ModoPruebas { get; set; }
    public string DestinatarioPruebas { get; set; } = "";
    public string RemitentePruebas { get; set; } = "onboarding@resend.dev";
    public bool Habilitado { get; set; }
    public string ApiKey { get; set; } = "";
    public string SitioUrl { get; set; } = "";

    public bool ConfiguracionValida() => (!ModoPruebas ||
            (RemitentePruebas == "onboarding@resend.dev" && CorreoReservaService.DireccionValida(DestinatarioPruebas)))
        && !string.IsNullOrWhiteSpace(ApiKey) && !ApiKey.Any(char.IsWhiteSpace)
        && Uri.TryCreate(SitioUrl, UriKind.Absolute, out var sitio) && sitio.Scheme == Uri.UriSchemeHttps
        && !sitio.IsLoopback && sitio.HostNameType == UriHostNameType.Dns && sitio.Host.Contains('.')
        && sitio.AbsolutePath == "/" && sitio.Query.Length == 0 && sitio.Fragment.Length == 0 && sitio.UserInfo.Length == 0;
}

public sealed class CorreoReservaService(PcpShootingDbContext db, ISupabaseUsuariosPersistence cuentas,
    IHttpClientFactory clientes, IOptions<CorreoReservaOptions> options, TimeProvider reloj, ILogger<CorreoReservaService> log)
{
    private static readonly Uri Resend = new("https://api.resend.com/emails");
    private static readonly TimeSpan VigenciaAviso = TimeSpan.FromHours(23);

    internal static void Encolar(PcpShootingDbContext db, ReservaWeb reserva, PagoReserva pago, bool sandbox = false)
    {
        if (pago.EsPrueba != sandbox || (sandbox && !pago.EsClip) || reserva.EsCanjePremio || reserva.PagoConfirmadoEnUtc.HasValue
            || pago.Estado != EstadoPago.Confirmado || pago.ConfirmadoEnUtc is not DateTime confirmado) return;
        db.Add(new CorreoReservaPagada
        {
            Id = reserva.Id, EsPrueba = sandbox, Version = Guid.NewGuid(),
            CreadoEnUtc = confirmado, ProximoIntentoEnUtc = confirmado
        });
    }

    public async Task EjecutarCicloAsync(CancellationToken ct)
    {
        var config = options.Value;
        if (!config.Habilitado || !config.ConfiguracionValida()) return;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var ids = await db.Set<CorreoReservaPagada>().AsNoTracking()
            .Where(c => c.Resultado == null && c.ProximoIntentoEnUtc <= ahora &&
                (c.EsPrueba == config.ModoPruebas || c.CreadoEnUtc <= ahora - VigenciaAviso))
            .OrderBy(c => c.ProximoIntentoEnUtc).ThenBy(c => c.Id).Take(10)
            .Select(c => c.Id).ToArrayAsync(ct);
        foreach (var id in ids)
        {
            try { await ProcesarAsync(id, config, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (DbUpdateConcurrencyException) { /* Otra instancia tomó o procesó este correo. */ }
            catch (Exception ex) { log.LogWarning("Correo de reserva {ReservaId} pendiente ({Tipo}).", id, ex.GetType().Name); }
            finally { db.ChangeTracker.Clear(); }
        }
    }

    private async Task ProcesarAsync(Guid id, CorreoReservaOptions config, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var correo = await db.Set<CorreoReservaPagada>().Include(c => c.Reserva).ThenInclude(r => r.Participantes)
            .SingleOrDefaultAsync(c => c.Id == id && c.Resultado == null && c.ProximoIntentoEnUtc <= ahora, ct);
        if (correo is null) return;
        if (ahora >= correo.CreadoEnUtc + VigenciaAviso)
        {
            await CerrarAsync(correo, ResultadoCorreoReserva.Vencido, ct);
            return;
        }
        if (correo.EsPrueba != config.ModoPruebas) return;
        var para = correo.EsPrueba ? config.DestinatarioPruebas : await cuentas.ConsultarCorreoAsync(correo.Reserva.UsuarioId, ct);
        if (!DireccionValida(para) || (!correo.EsPrueba && await cuentas.BuscarCuentaConfirmadaAsync(para!, ct) != correo.Reserva.UsuarioId))
        {
            await CerrarAsync(correo, ResultadoCorreoReserva.SinDestinatario, ct);
            return;
        }
        if (correo.MensajeJson is null)
        {
            var de = correo.EsPrueba ? config.RemitentePruebas : await db.ConfiguracionAvisos.AsNoTracking().Where(a => a.Id == ConfiguracionAvisos.IdUnico)
                .Select(a => a.NotifyEmail).SingleOrDefaultAsync(ct);
            if (!DireccionValida(de))
            {
                await PosponerAsync(correo, ahora.AddMinutes(15), ct);
                return;
            }
            correo.MensajeJson = PlantillaReserva.Crear(correo.Reserva, config.SitioUrl, de!, para!, correo.EsPrueba);
        }
        else
        {
            using var original = JsonDocument.Parse(correo.MensajeJson);
            var destino = original.RootElement.GetProperty("to")[0].GetString();
            if (!string.Equals(para, destino, StringComparison.Ordinal) ||
                (correo.EsPrueba && (original.RootElement.GetProperty("to").GetArrayLength() != 1 ||
                    original.RootElement.GetProperty("from").GetString() != config.RemitentePruebas)))
            {
                await CerrarAsync(correo, ResultadoCorreoReserva.SinDestinatario, ct);
                return;
            }
        }
        // Guardar el cuerpo exacto y reservar el intento antes de llamar al proveedor.
        ahora = reloj.GetUtcNow().UtcDateTime;
        if (ahora >= correo.CreadoEnUtc + VigenciaAviso)
        {
            await CerrarAsync(correo, ResultadoCorreoReserva.Vencido, ct);
            return;
        }
        correo.Intentos++;
        await PosponerAsync(correo, ahora.AddMinutes(2), ct);

        using var peticion = new HttpRequestMessage(HttpMethod.Post, Resend);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey);
        peticion.Headers.Add("Idempotency-Key", $"reserva-pagada/{id:D}");
        peticion.Content = new StringContent(correo.MensajeJson, Encoding.UTF8, "application/json");
        using var plazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
        plazo.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            using var cliente = clientes.CreateClient(nameof(CorreoReservaService));
            using var respuesta = await cliente.SendAsync(peticion, plazo.Token);
            if (respuesta.IsSuccessStatusCode)
            {
                using var datos = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(plazo.Token));
                if (datos.RootElement.ValueKind == JsonValueKind.Object && datos.RootElement.TryGetProperty("id", out var identificador)
                    && identificador.ValueKind == JsonValueKind.String && Guid.TryParse(identificador.GetString(), out var proveedorId))
                {
                    correo.ProveedorId = proveedorId;
                    await CerrarAsync(correo, ResultadoCorreoReserva.Aceptado, ct);
                    return;
                }
            }
            else if ((int)respuesta.StatusCode < 500 && (int)respuesta.StatusCode is not (401 or 403 or 408 or 409 or 429))
            {
                await CerrarAsync(correo, ResultadoCorreoReserva.Rechazado, ct);
                return;
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
        catch (HttpRequestException) { }
        catch (JsonException) { }

        var minutos = Math.Min(60, 1 << Math.Min(correo.Intentos, 6));
        await PosponerAsync(correo, reloj.GetUtcNow().UtcDateTime.AddMinutes(minutos), ct);
    }

    internal static bool DireccionValida(string? correo) => correo is { Length: <= 254 }
        && MailAddress.TryCreate(correo, out var direccion) && direccion.Address == correo;

    private Task PosponerAsync(CorreoReservaPagada correo, DateTime cuando, CancellationToken ct)
    {
        correo.ProximoIntentoEnUtc = cuando;
        correo.Version = Guid.NewGuid();
        return db.SaveChangesAsync(ct);
    }

    private Task CerrarAsync(CorreoReservaPagada correo, ResultadoCorreoReserva resultado, CancellationToken ct)
    {
        correo.Resultado = resultado;
        correo.ProcesadoEnUtc = reloj.GetUtcNow().UtcDateTime;
        correo.MensajeJson = null;
        correo.Version = Guid.NewGuid();
        return db.SaveChangesAsync(ct);
    }
}
