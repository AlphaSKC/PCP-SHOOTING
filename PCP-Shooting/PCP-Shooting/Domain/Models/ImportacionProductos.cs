using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Models;

public sealed class FilaImportacionProducto
{
    public int? Fila { get; init; }
    public string Sku { get; init; } = "";
    public string Nombre { get; init; } = "";
    public string? Descripcion { get; init; }
    public string? NotasMarkdown { get; init; }
    public decimal? Precio { get; init; }
    public long? Existencia { get; init; }
    public bool? Publicado { get; init; }
    public bool? EsVendible { get; init; }
    public CategoriaProducto? CategoriaProducto { get; init; }
    public string? Categoria { get; init; }
    public string? Subcategoria { get; init; }
    public string? Marca { get; init; }
    public string? NombreOpcion { get; init; }
    public IReadOnlyList<OpcionImportacionProducto?>? Opciones { get; init; }
}
public sealed class OpcionImportacionProducto
{
    public string Sku { get; init; } = "";
    public string Valor { get; init; } = "";
    public decimal Precio { get; init; }
    public long? Existencia { get; init; }
    public bool? Activa { get; init; }
}
public sealed record FilaImportacionResultado(int Fila,string Sku,string Resultado,string Mensaje,Guid? ProductoId);
public sealed record ImportacionProductosResultado(bool SoloValidar,bool Valido,bool Aplicado,int Total,Guid? IdLote,
    IReadOnlyList<FilaImportacionResultado> Filas);
