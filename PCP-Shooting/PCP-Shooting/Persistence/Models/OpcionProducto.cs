namespace PCP_Shooting.Persistence.Models;

public sealed class OpcionProducto
{
    public Guid Id { get; set; }
    public Guid ProductoId { get; set; }
    public required string Sku { get; set; }
    public required string Valor { get; set; }
    public decimal Precio { get; set; }
    public int Orden { get; set; }
    public bool Activa { get; set; } = true;
}
