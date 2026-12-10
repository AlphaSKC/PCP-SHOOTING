using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Domain.Models;
using System.Text.Json;

namespace PCP_Shooting.Domain.Interfaces;

public sealed record FichaProducto(Guid Id, string Sku, string Nombre, string? Descripcion, JsonElement? EspecificacionesTecnicas,
    CategoriaProducto Categoria = CategoriaProducto.SinClasificar,
    string? ImagenUrl = null, string? NotasMarkdown = null, bool UsaTallas = false, IReadOnlyList<ExistenciaTalla>? Tallas = null,
    CategoriaTiendaReferencia? CategoriaTienda = null, MarcaTiendaReferencia? Marca = null)
{
    public DateTime? CreadoEnUtc { get; init; }
    public string? NombreOpcion { get; init; }
    public decimal? Precio { get; init; }
    public Guid VersionOpciones { get; init; }
    public IReadOnlyList<OpcionProductoConsulta> Opciones { get; init; } = Array.Empty<OpcionProductoConsulta>();
    public IReadOnlyList<FotoProductoResultado> Imagenes { get; init; } = Array.Empty<FotoProductoResultado>();
}

public interface IProductosService
{
    Task<FichaProducto?> ConsultarFichaAsync(string sku, CancellationToken cancellationToken = default);
    Task<PaginaConsulta<ProductoCatalogo>> ListarCatalogoAsync(FiltroProductos filtro, CancellationToken ct);
    Task<PaginaConsulta<ProductoGestion>> ListarGestionAsync(FiltroProductosAdministrativo filtro, CancellationToken ct);
}
