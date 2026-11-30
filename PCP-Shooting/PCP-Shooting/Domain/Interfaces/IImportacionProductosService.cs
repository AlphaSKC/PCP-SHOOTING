using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Domain.Interfaces;

public interface IImportacionProductosService
{
    Task<ImportacionProductosResultado> EjecutarAsync(Guid actor,IReadOnlyList<FilaImportacionProducto?> filas,
        bool soloValidar,Guid? idLote,CancellationToken ct);
}
