using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Domain.Interfaces;

public interface IOpcionesProductoService
{
    Task<OpcionesProductoGestion> ConsultarAsync(Guid id,CancellationToken ct);
    Task<OpcionesProductoGestion> GuardarAsync(Guid id,GuardarOpcionesProducto datos,CancellationToken ct);
}
