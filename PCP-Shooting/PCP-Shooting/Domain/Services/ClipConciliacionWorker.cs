using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

/// <summary>Reconsulta pagos conocidos aunque el comprador cierre el sitio; nunca crea cargos.</summary>
public sealed class ClipConciliacionWorker(IServiceScopeFactory scopes, IOptions<ClipSandboxOptions> options,
    ILogger<ClipConciliacionWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        try {
            while (await timer.WaitForNextTickAsync(stoppingToken)) {
                if (!options.Value.Enabled || !options.Value.CheckoutEnabled || !options.Value.ConciliacionEnabled) continue;
                try {
                    await using var read = scopes.CreateAsyncScope();
                    var db = read.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
                    var ids = await db.IntentosPagoClip.AsNoTracking().Where(i => i.Entorno == options.Value.Environment && i.PaymentId != null && i.AplicadoEnUtc == null && i.Estado != EstadoIntentoClip.Rechazado)
                        .OrderBy(i => i.UltimaConsultaEnUtc ?? i.CreadoEnUtc).Take(10).Select(i => i.Id).ToArrayAsync(stoppingToken);
                    foreach (var id in ids) {
                        try {
                            await using var scope = scopes.CreateAsyncScope();
                            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken); timeout.CancelAfter(TimeSpan.FromSeconds(30));
                            await scope.ServiceProvider.GetRequiredService<ClipCheckoutService>().ConsultarAsync(Guid.Empty, id, true, timeout.Token);
                        } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                        catch (Exception e) { log.LogWarning("Intento Clip {Id} pendiente de conciliación ({Tipo}).", id, e.GetType().Name); }
                    }
                } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception e) { log.LogWarning("Conciliación Clip pendiente ({Tipo}).", e.GetType().Name); }
            }
        } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
