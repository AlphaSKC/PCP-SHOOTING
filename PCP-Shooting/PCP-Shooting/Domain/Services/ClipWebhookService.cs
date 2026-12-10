using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed record NotificacionClip(Guid Id, string Origin, [property: JsonPropertyName("event_type")] string EventType);

/// <summary>La notificación solo encola una consulta autenticada; nunca acredita su estado declarado.</summary>
public sealed class ClipWebhookService(PcpShootingDbContext db, ITransaccionesPersistence tx, IOptions<ClipSandboxOptions> options,
    ClipCheckoutService checkout, TimeProvider reloj)
{
    public async Task RecibirAsync(Guid id, string? token, NotificacionClip aviso, CancellationToken ct)
    {
        if (!options.Value.Enabled || !options.Value.CheckoutEnabled || !options.Value.WebhookEnabled)
            throw new OperacionException(404, "Webhook Clip no disponible.");
        if (aviso.Id == Guid.Empty || aviso.Origin != "payments-api" || aviso.EventType is not ("INSERT" or "UPDATE"))
            throw new OperacionException(400, "Notificación de Clip inválida.");
        if (token?.Length != 64) throw new OperacionException(404, "Callback inexistente.");
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        await tx.EjecutarAsync(async () => {
            var intento = await db.IntentosPagoClip.SingleOrDefaultAsync(i => i.Id == id, ct);
            if (intento?.WebhookTokenHash == null || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(intento.WebhookTokenHash), hash))
                throw new OperacionException(404, "Callback inexistente.");
            if (intento.Entorno != options.Value.Environment || intento.AplicadoEnUtc != null || intento.Estado == EstadoIntentoClip.Rechazado) return true;
            if ((intento.PaymentId.HasValue && intento.PaymentId != aviso.Id) || (intento.WebhookPaymentId.HasValue && intento.WebhookPaymentId != aviso.Id)) return true;
            var ahora = reloj.GetUtcNow().UtcDateTime;
            intento.WebhookPaymentId = aviso.Id; intento.WebhookVersion = Guid.NewGuid(); intento.WebhookRecibidoEnUtc = ahora;
            if (!intento.WebhookPendiente) intento.WebhookProximaConsultaEnUtc = ahora;
            intento.WebhookPendiente = true;
            return true;
        }, ct);
    }

    public async Task ProcesarAsync(Guid id, CancellationToken ct)
    {
        if (!options.Value.Enabled || !options.Value.CheckoutEnabled || !options.Value.WebhookEnabled) return;
        var intento = await db.IntentosPagoClip.AsNoTracking().SingleOrDefaultAsync(i => i.Id == id && i.Entorno == options.Value.Environment
            && i.WebhookPendiente && i.WebhookProximaConsultaEnUtc <= reloj.GetUtcNow().UtcDateTime, ct);
        if (intento == null) return;
        try {
            await checkout.ConsultarAsync(Guid.Empty, id, true, ct, intento.PaymentId.HasValue ? null : intento.WebhookPaymentId);
            await Programar(intento, false, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) {
            db.ChangeTracker.Clear();
            using var recuperacion = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await Programar(intento, true, recuperacion.Token);
            throw;
        }
        catch {
            db.ChangeTracker.Clear();
            await Programar(intento, true, ct);
            throw;
        }
    }

    private Task<bool> Programar(IntentoPagoClip observado, bool fallo, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        return tx.EjecutarAsync(async () => {
        var actual = await db.IntentosPagoClip.SingleAsync(i => i.Id == observado.Id, ct);
        // Un aviso recibido durante el GET conserva su propio turno de procesamiento.
        if (actual.WebhookVersion != observado.WebhookVersion) return false;
        var terminal = actual.AplicadoEnUtc.HasValue || actual.Estado == EstadoIntentoClip.Rechazado;
        actual.WebhookPendiente = !terminal;
        actual.WebhookFallos = fallo ? Math.Min(30, actual.WebhookFallos + 1) : 0;
        actual.WebhookProximaConsultaEnUtc = terminal ? null : reloj.GetUtcNow().UtcDateTime.AddSeconds(fallo
            ? Math.Min(300, 5 * Math.Pow(2, Math.Min(actual.WebhookFallos, 6))) : 30);
        return true;
        }, ct);
    }
}
