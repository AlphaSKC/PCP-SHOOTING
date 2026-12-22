namespace PCP_Shooting.Persistence.Models;

public sealed class ReservaWeb
{
    public Guid VersionBeneficiarios { get; set; } = Guid.NewGuid();
    public EstadoAsistenciaReserva EstadoAsistencia { get; set; }
    public DateTime? AsistenciaRegistradaEnUtc { get; set; }
    public Guid? AsistenciaRegistradaPorId { get; set; }
    public bool LlegadaConQr { get; set; }
    public Guid VersionAsistencia { get; set; } = Guid.NewGuid();
    public Guid Id { get; set; }
    public Guid? ApartadoId { get; set; }
    public Guid UsuarioId { get; set; }
    public DateTime? ReglamentoAceptadoEnUtc { get; set; }
    public string? ReglamentoUrl { get; set; }
    public Guid CreadoPorId { get; set; }
    public bool EsMostrador { get; set; }
    public bool EsCanjePremio { get; set; }
    public EntornoClip? EntornoTarifaCartaq { get; set; }
    public PerfilUsuario Usuario { get; set; } = null!;
    public PerfilUsuario CreadoPor { get; set; } = null!;
    public Guid PaqueteId { get; set; }
    public Guid PaqueteVersion { get; set; }
    public required string CodigoPaquete { get; set; }
    public required string NombrePaquete { get; set; }
    public string? DescripcionPaquete { get; set; }
    public required string IncluyeMarkdown { get; set; }
    public string? RequisitosMarkdown { get; set; }
    public required string SolicitudHash { get; set; }
    public decimal PrecioPorPersona { get; set; }
    public decimal? PrecioSocioInformativo { get; set; }
    public decimal Total { get; set; }
    public DateOnly Fecha { get; set; }
    public TimeOnly Hora { get; set; }
    public required string ZonaHoraria { get; set; }
    public DateTime InicioUtc { get; set; }
    public DateTime FinActividadUtc { get; set; }
    public DateTime FinOcupacionUtc { get; set; }
    public DateTime VencePagoEnUtc { get; set; }
    public DateTime? LiberadoEnUtc { get; set; }
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? PagoConfirmadoEnUtc { get; set; }
    public ICollection<PagoReserva> Pagos { get; } = new List<PagoReserva>();
    public ICollection<ParticipanteReserva> Participantes { get; } = new List<ParticipanteReserva>();
    public ICollection<ConsumoReserva> Consumibles { get; } = new List<ConsumoReserva>();
}

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<EstadoAsistenciaReserva>))]
public enum EstadoAsistenciaReserva { Pendiente=0, Utilizada=1, NoAsistio=2 }

public sealed class OperacionAsistencia
{
    public Guid Id { get; set; }
    public Guid ReservaId { get; set; }
    public Guid ActorId { get; set; }
    public string SolicitudHash { get; set; } = "";
    public System.Text.Json.JsonElement Resultado { get; set; }
}

public sealed class PagoReserva
{
    public bool EsPrueba { get; set; } = true;
    public bool AcreditaSellosPaquetes { get; set; }
    public bool EsClip { get; set; }
    public bool ConciliacionEnCurso { get; set; }
    public DateTime? UltimaConciliacionEnUtc { get; set; }
    public int PaginaConciliacion { get; set; } = 1;
    public Guid Id { get; set; }
    public Guid ReservaId { get; set; }
    public ReservaWeb Reserva { get; set; } = null!;
    public decimal Importe { get; set; }
    public string? PreferenciaMercadoPagoId { get; set; }
    public string? CheckoutUrl { get; set; }
    public string? ReferenciaExterna { get; set; }
    public EstadoPago Estado { get; set; }
    public DateTime CreadoEnUtc { get; set; }
    public DateTime? ConfirmadoEnUtc { get; set; }
}

public sealed class ParticipanteReserva
{
    public ICollection<ExtraReserva> Extras { get; } = new List<ExtraReserva>();
    public decimal? PrecioUnitarioCartaq { get; set; }
    public int CantidadPaquetes { get; set; } = 1;
    public Guid? ClientePersonaId { get; set; }
    public string? NumeroCliente { get; set; }
    public Guid Id { get; set; }
    public Guid ReservaId { get; set; }
    public ReservaWeb Reserva { get; set; } = null!;
    public Guid LineaId { get; set; }
    public LineaTiro Linea { get; set; } = null!;
    public required string Nombre { get; set; }
    public DateOnly Nacimiento { get; set; }
    public string? TutorNombre { get; set; }
    public DateOnly? TutorNacimiento { get; set; }
}

public sealed class OperacionBeneficiariosReserva
{
    public Guid Id { get; set; }
    public Guid ReservaId { get; set; }
    public Guid ActorId { get; set; }
    public string SolicitudHash { get; set; } = "";
    public System.Text.Json.JsonElement Resultado { get; set; }
    public DateTime FechaUtc { get; set; }
}

public sealed class ConsumoReserva
{
    public Guid Id { get; set; }
    public Guid ReservaId { get; set; }
    public ReservaWeb Reserva { get; set; } = null!;
    public Guid ProductoId { get; set; }
    public required string Sku { get; set; }
    public required string Nombre { get; set; }
    public int CantidadPorPersona { get; set; }
    public int CantidadTotal { get; set; }
}
