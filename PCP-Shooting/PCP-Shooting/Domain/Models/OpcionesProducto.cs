using System.ComponentModel.DataAnnotations;

namespace PCP_Shooting.Domain.Models;

public sealed class GuardarOpcionesProducto
{
    public Guid? Version { get; init; }
    [StringLength(40)] public string? NombreOpcion { get; init; }
    [Required,MaxLength(100)] public IReadOnlyList<GuardarOpcionProducto> Opciones { get; init; } = Array.Empty<GuardarOpcionProducto>();
}
public sealed class GuardarOpcionProducto
{
    [Required,StringLength(80)] public string Sku { get; init; } = "";
    [Required,StringLength(60)] public string Valor { get; init; } = "";
    public decimal Precio { get; init; }
    public bool Activa { get; init; } = true;
}
public sealed record OpcionProductoConsulta(Guid Id,string Sku,string Valor,decimal Precio,int Orden,bool Activa,long Existencia,bool Agotado);
public sealed record OpcionesProductoGestion(Guid ProductoId,string? NombreOpcion,Guid Version,IReadOnlyList<OpcionProductoConsulta> Opciones);
