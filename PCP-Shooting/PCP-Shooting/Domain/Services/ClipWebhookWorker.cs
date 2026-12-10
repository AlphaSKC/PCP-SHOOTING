using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Persistence;
namespace PCP_Shooting.Domain.Services;

public sealed class ClipWebhookWorker(IServiceScopeFactory scopes, IOptions<ClipSandboxOptions> options,
    TimeProvider reloj, ILogger<ClipWebhookWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try {
            while (await timer.WaitForNextTickAsync(stoppingToken)) {
                try { await ProcesarLoteAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception e) { log.LogWarning("Recepción Clip pendiente ({Tipo}).", e.GetType().Name); }
            }
        } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    public async Task ProcesarLoteAsync(CancellationToken ct)
    {
        if (!options.Value.Enabled || !options.Value.CheckoutEnabled || !options.Value.WebhookEnabled) return;
        await using var read = scopes.CreateAsyncScope();
        var db = read.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var ids = await db.IntentosPagoClip.AsNoTracking().Where(i => i.Entorno == options.Value.Environment && i.WebhookPendiente
            && i.WebhookProximaConsultaEnUtc <= ahora).OrderBy(i => i.WebhookProximaConsultaEnUtc).ThenBy(i => i.Id).Take(10).Select(i => i.Id).ToArrayAsync(ct);
        foreach (var id in ids) {
            try {
                await using var scope = scopes.CreateAsyncScope();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(30));
                await scope.ServiceProvider.GetRequiredService<ClipWebhookService>().ProcesarAsync(id, timeout.Token);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception e) { log.LogWarning("Aviso Clip {Id} pendiente de verificación ({Tipo}).", id, e.GetType().Name); }
        }
    }
}
