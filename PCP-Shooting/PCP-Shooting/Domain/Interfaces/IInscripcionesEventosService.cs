using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Interfaces;

public interface IInscripcionesEventosService
{
    Task<decimal> PrepararPagoAsync(Guid usuario,Guid inscripcion,EntornoClip entorno,decimal? importe,Guid? version,CancellationToken ct);
    Task<DateTime?> ActualizarPagoAsync(Guid inscripcion,Guid paymentId,bool aprobado,bool rechazado,CancellationToken ct);
}
