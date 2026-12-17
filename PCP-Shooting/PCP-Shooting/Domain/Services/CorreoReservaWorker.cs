using Microsoft.Extensions.Options;

namespace PCP_Shooting.Domain.Services;

public sealed class CorreoReservaWorker(IServiceScopeFactory scopes, IOptions<CorreoReservaOptions> options,
    ILogger<CorreoReservaWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Habilitado) return;
        if (!options.Value.ConfiguracionValida())
        {
            log.LogWarning("Correo de reservas habilitado sin configuración válida.");
            return;
        }
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<CorreoReservaService>().EjecutarCicloAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception ex) { log.LogWarning("Cola de correo pendiente ({Tipo}).", ex.GetType().Name); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
