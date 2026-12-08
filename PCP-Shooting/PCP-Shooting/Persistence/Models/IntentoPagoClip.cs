namespace PCP_Shooting.Persistence.Models;

public enum EstadoIntentoClip { Creando = 0, Pendiente = 1, Aprobado = 2, Rechazado = 3, Revision = 4 }

public sealed class IntentoPagoClip
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Guid? PedidoId { get; set; }
    public Guid? ReservaId { get; set; }
    public decimal Importe { get; set; }
    public required string SolicitudHash { get; set; }
    public Guid? PaymentId { get; set; }
    public EstadoIntentoClip Estado { get; set; }
    public string Codigo { get; set; } = "";
    public string? AutenticacionUrl { get; set; }
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? UltimaConsultaEnUtc { get; set; }
    public DateTime? AplicadoEnUtc { get; set; }
}
