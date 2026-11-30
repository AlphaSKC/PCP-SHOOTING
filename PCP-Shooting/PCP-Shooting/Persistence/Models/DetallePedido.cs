namespace PCP_Shooting.Persistence.Models;

public sealed class DetallePedido
{
    public Guid Id { get; set; }
    public Guid PedidoId { get; set; }
    public Pedido Pedido { get; set; } = null!;
    public Guid ProductoId { get; set; }
    public TallaPlayera? Talla { get; set; }
    public Guid? OpcionId { get; set; }
    public string? OpcionSku { get; set; }
    public string? OpcionValor { get; set; }
    public string? NombreOpcion { get; set; }
    public Producto Producto { get; set; } = null!;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}
