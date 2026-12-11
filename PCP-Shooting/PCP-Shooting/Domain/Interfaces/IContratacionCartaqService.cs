using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Interfaces;

public interface IContratacionCartaqService
{
    PlanCartaqConsulta Plan();
    Task<CotizacionCartaqConsulta> CotizarAsync(Guid actor, Guid persona, bool operativa, CancellationToken ct);
    Task<ContratacionCartaqConsulta> CrearAsync(Guid actor, CrearContratacionCartaq datos, bool operativa, CancellationToken ct);
    Task<ContratacionCartaqConsulta> ConsultarAsync(Guid actor, Guid id, bool operativa, CancellationToken ct);
    Task<PaginaConsulta<ContratacionCartaqConsulta>> ListarAsync(Guid actor, Guid? persona, bool operativa, FiltroPagina filtro, CancellationToken ct);
    Task<decimal> PrepararPagoAsync(Guid usuario, Guid contrato, EntornoClip entorno, decimal? importe, Guid? version, CancellationToken ct);
    Task<DateTime?> ActualizarPagoAsync(Guid contrato, Guid paymentId, bool aprobado, bool rechazado, DateTime? fechaPago, CancellationToken ct);
}
