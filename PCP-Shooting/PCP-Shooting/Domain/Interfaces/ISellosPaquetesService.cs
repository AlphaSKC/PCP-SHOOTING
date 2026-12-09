using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Interfaces;

public interface ISellosPaquetesService
{
    Task<bool> ValidarAntesPagoAsync(ReservaWeb reserva, bool esPrueba, CancellationToken ct);
    // Se ejecuta dentro de la transacción de confirmación del pago, sin abrir otra transacción.
    Task AcreditarPagoAsync(PagoReserva pago, CancellationToken ct);
    Task<SaldoSellosPaquetesConsulta> PropioAsync(Guid actor, FiltroPagina filtro, CancellationToken ct);
    Task<SaldoSellosPaquetesConsulta> ConsultarAsync(Guid actor, Guid persona, bool operativa, FiltroPagina filtro, CancellationToken ct);
    Task<AcreditacionSellosConsulta> ConciliarAsync(Guid actor, Guid pago, CancellationToken ct);
}
