namespace PCP_Shooting.Domain.Models;

public sealed record PedidoResumen(
    Guid Id, DateTime CreadoEnUtc, string Estado, DateTime? RecogidoEnUtc);

public sealed record DetallePedidoConsulta(Guid ProductoId, int Cantidad, decimal PrecioUnitario,
    PCP_Shooting.Persistence.Models.TallaPlayera? Talla = null)
{
    public Guid? OpcionId { get; init; }
    public string? OpcionSku { get; init; }
    public string? OpcionValor { get; init; }
    public string? NombreOpcion { get; init; }
}

public sealed record PedidoConsulta(
    PedidoResumen Resumen,
    IReadOnlyList<DetallePedidoConsulta> Detalles,
    decimal Total,
    decimal ImporteConfirmado);
