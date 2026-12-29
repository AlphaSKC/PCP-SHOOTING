namespace PCP_Shooting.Persistence.Models;

public enum EstadoIntentoClip { Creando = 0, Pendiente = 1, Aprobado = 2, Rechazado = 3, Revision = 4 }
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<EntornoClip>))]
public enum EntornoClip { Sandbox = 0, Production = 1 }

public sealed class IntentoPagoClip
{
    public Guid Id { get; set; }
    public EntornoClip Entorno { get; set; }
    public Guid UsuarioId { get; set; }
    public Guid? OrdenAlimentosId { get; set; }
    public Guid? PedidoId { get; set; }
    public Guid? ReservaId { get; set; }
    public Guid? ContratacionCartaqId { get; set; }
    public Guid? InscripcionEventoId {get;set;}
    public decimal Importe { get; set; }
    public required string SolicitudHash { get; set; }
    public Guid? PaymentId { get; set; }
    public EstadoIntentoClip Estado { get; set; }
    public string Codigo { get; set; } = "";
    public string? AutenticacionUrl { get; set; }
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? UltimaConsultaEnUtc { get; set; }
    public DateTime? AplicadoEnUtc { get; set; }
    public string? WebhookTokenHash { get; set; }
    public Guid? WebhookPaymentId { get; set; }
    public Guid? WebhookVersion { get; set; }
    public bool WebhookPendiente { get; set; }
    public DateTime? WebhookRecibidoEnUtc { get; set; }
    public DateTime? WebhookProximaConsultaEnUtc { get; set; }
    public int WebhookFallos { get; set; }
}
