using System.Globalization;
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
    public bool Habilitado { get; set; }
    public string ApiKey { get; set; } = "";
    public string SitioUrl { get; set; } = "";

    public bool ConfiguracionValida() => !string.IsNullOrWhiteSpace(ApiKey) && !ApiKey.Any(char.IsWhiteSpace)
        && Uri.TryCreate(SitioUrl, UriKind.Absolute, out var sitio) && sitio.Scheme == Uri.UriSchemeHttps
        && !sitio.IsLoopback && sitio.HostNameType == UriHostNameType.Dns && sitio.Host.Contains('.')
        && sitio.AbsolutePath == "/" && sitio.Query.Length == 0 && sitio.Fragment.Length == 0 && sitio.UserInfo.Length == 0;
}

public sealed class CorreoReservaService(PcpShootingDbContext db, ISupabaseUsuariosPersistence cuentas,
    IHttpClientFactory clientes, IOptions<CorreoReservaOptions> options, TimeProvider reloj, ILogger<CorreoReservaService> log)
{
    private static readonly Uri Resend = new("https://api.resend.com/emails");
    private static readonly TimeSpan VigenciaAviso = TimeSpan.FromHours(23);
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-MX");

    internal static void Encolar(PcpShootingDbContext db, ReservaWeb reserva, PagoReserva pago)
    {
        if (pago.EsPrueba || reserva.EsCanjePremio || reserva.PagoConfirmadoEnUtc.HasValue
            || pago.Estado != EstadoPago.Confirmado || pago.ConfirmadoEnUtc is not DateTime confirmado) return;
        db.Add(new CorreoReservaPagada
        {
            Id = reserva.Id, Version = Guid.NewGuid(),
            CreadoEnUtc = confirmado, ProximoIntentoEnUtc = confirmado
        });
    }

    public async Task EjecutarCicloAsync(CancellationToken ct)
    {
        var config = options.Value;
        if (!config.Habilitado || !config.ConfiguracionValida()) return;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var ids = await db.Set<CorreoReservaPagada>().AsNoTracking()
            .Where(c => c.Resultado == null && c.ProximoIntentoEnUtc <= ahora)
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
        var correo = await db.Set<CorreoReservaPagada>().Include(c => c.Reserva)
            .SingleOrDefaultAsync(c => c.Id == id && c.Resultado == null && c.ProximoIntentoEnUtc <= ahora, ct);
        if (correo is null) return;
        if (ahora >= correo.CreadoEnUtc + VigenciaAviso)
        {
            await CerrarAsync(correo, ResultadoCorreoReserva.Vencido, ct);
            return;
        }
        var para = await cuentas.ConsultarCorreoAsync(correo.Reserva.UsuarioId, ct);
        if (!DireccionValida(para) || await cuentas.BuscarCuentaConfirmadaAsync(para!, ct) != correo.Reserva.UsuarioId)
        {
            await CerrarAsync(correo, ResultadoCorreoReserva.SinDestinatario, ct);
            return;
        }
        if (correo.MensajeJson is null)
        {
            var de = await db.ConfiguracionAvisos.AsNoTracking().Where(a => a.Id == ConfiguracionAvisos.IdUnico)
                .Select(a => a.NotifyEmail).SingleOrDefaultAsync(ct);
            if (!DireccionValida(de))
            {
                await PosponerAsync(correo, ahora.AddMinutes(15), ct);
                return;
            }
            correo.MensajeJson = CrearMensaje(correo.Reserva, config.SitioUrl, de!, para!);
        }
        else
        {
            using var original = JsonDocument.Parse(correo.MensajeJson);
            var destino = original.RootElement.GetProperty("to")[0].GetString();
            if (!string.Equals(para, destino, StringComparison.Ordinal))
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

    private static bool DireccionValida(string? correo) => correo is { Length: <= 254 }
        && MailAddress.TryCreate(correo, out var direccion) && direccion.Address == correo;

    private static string CrearMensaje(ReservaWeb reserva, string sitio, string de, string para)
    {
        var folio = reserva.Id.ToString("N")[..8].ToUpperInvariant();
        var enlace = new Uri(new Uri(sitio), $"/reservar/confirmacion/{reserva.Id:D}");
        var mensaje = $"""
            Tu reserva {folio} quedó pagada.

            Fecha: {reserva.Fecha.ToString("dd 'de' MMMM 'de' yyyy", Cultura)}
            Hora: {reserva.Hora.ToString("HH:mm", Cultura)} (hora local del club)

            Consulta el detalle con tu cuenta en {enlace}
            """;
        return JsonSerializer.Serialize(new { from = de, to = new[] { para }, subject = $"PCP Shooting · Reserva {folio} pagada", text = mensaje });
    }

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
