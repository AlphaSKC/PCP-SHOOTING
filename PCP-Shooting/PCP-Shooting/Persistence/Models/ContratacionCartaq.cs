using System.Text.Json.Serialization;
namespace PCP_Shooting.Persistence.Models;

[JsonConverter(typeof(JsonStringEnumConverter<TipoContratacionCartaq>))]
public enum TipoContratacionCartaq { Alta = 0, Renovacion = 1 }
[JsonConverter(typeof(JsonStringEnumConverter<EstadoContratacionCartaq>))]
public enum EstadoContratacionCartaq { PendientePago = 0, PagadaPendienteActivacion = 1, PagadaPendienteDefinicion = 2, Activada = 3 }

public sealed class ContratacionCartaq
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Guid ClientePersonaId { get; set; }
    public Guid CreadoPorId { get; set; }
    public Guid? ContratacionAnteriorId { get; set; }
    public Guid? RegularizacionCartaqId { get; set; }
    public Guid? RevisadoPorId { get; set; }
    public DateTime? RevisionAprobadaEnUtc { get; set; }
    public EntornoClip Entorno { get; set; }
    public TipoContratacionCartaq Tipo { get; set; }
    public EstadoContratacionCartaq Estado { get; set; }
    public decimal Inscripcion { get; set; }
    public decimal Anualidad { get; set; }
    public decimal Total { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public string SolicitudHash { get; set; } = "";
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? PagoConfirmadoEnUtc { get; set; }
    public DateTime? PagoEfectuadoEnUtc { get; set; }
    public string MotivoPendiente { get; set; } = "";
    public DateOnly? InicioPropuesto { get; set; }
    public DateOnly? FinPropuestoExclusivo { get; set; }
}

public sealed class PagoCartaq
{
    public Guid Id { get; set; }
    public Guid ContratacionId { get; set; }
    public decimal Importe { get; set; }
    public EntornoClip Entorno { get; set; }
    public EstadoPago Estado { get; set; }
    public string? ReferenciaExterna { get; set; }
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? ConfirmadoEnUtc { get; set; }
}
