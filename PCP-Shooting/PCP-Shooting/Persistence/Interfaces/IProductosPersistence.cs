using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Interfaces;

public interface IProductosPersistence
{
    Task<IReadOnlyList<OpcionProductoConsulta>> ConsultarOpcionesAsync(Guid productoId,CancellationToken ct);
    Task<IReadOnlyList<ExistenciaTalla>> ConsultarTallasAsync(Guid productoId, CancellationToken ct);
    Task<Producto?> BuscarPorSkuAsync(string sku, CancellationToken cancellationToken = default);
    void Agregar(Producto producto);
    Task<PaginaConsulta<ProductoCatalogo>> ListarCatalogoAsync(FiltroProductos filtro, CancellationToken ct);
    Task<ProductoCatalogo?> ConsultarAlimentoAsync(string sku, CancellationToken ct);
    Task<PaginaConsulta<ProductoGestion>> ListarGestionAsync(FiltroProductosAdministrativo filtro, CancellationToken ct);
}
