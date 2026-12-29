using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class VencimientosAlimentos(PcpShootingDbContext db, ITransaccionesPersistence tx, TimeProvider reloj)
{
    public Task<int> LiberarAsync(CancellationToken ct) => tx.EjecutarAsync(async () =>
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        // Un intento sin respuesta también puede haber generado un cargo.
        var vencidas = await db.Set<OrdenAlimentos>().Where(o =>
            o.Estado == EstadoOrdenAlimentos.PendientePago && o.VencePagoEnUtc <= ahora &&
            !db.IntentosPagoClip.Any(i => i.OrdenAlimentosId == o.Id && i.Estado != EstadoIntentoClip.Rechazado))
            .OrderBy(o => o.VencePagoEnUtc).ThenBy(o => o.Id).Take(100)
            .Include(o => o.Detalles).ToListAsync(ct);
        foreach (var orden in vencidas)
        {
            foreach (var detalle in orden.Detalles) detalle.CantidadApartada = 0;
            orden.Estado = EstadoOrdenAlimentos.Vencida;
            orden.ActualizadaEnUtc = ahora;
            orden.Version = Guid.NewGuid();
        }
        return vencidas.Count;
    }, ct);
}

public sealed class VencimientosAlimentosWorker(IServiceScopeFactory scopes,
    ILogger<VencimientosAlimentosWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<VencimientosAlimentos>().LiberarAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                log.LogWarning("No se completó el vencimiento de alimentos ({Tipo}). Se reintentará.", ex.GetType().Name);
            }
        }
    }
}
