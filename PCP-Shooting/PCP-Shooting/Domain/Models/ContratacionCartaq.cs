using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Models;

public sealed class ContratacionCartaqOptions { public bool Habilitada { get; set; } }
public sealed class CrearContratacionCartaq
{
    public Guid IdOperacion { get; init; }
    public Guid ClientePersonaId { get; init; }
    public Guid? ContratacionAnteriorId { get; init; }
    [JsonRequired, EnumDataType(typeof(TipoContratacionCartaq))] public TipoContratacionCartaq TipoEsperado { get; init; }
    [Required, Range(typeof(decimal), "0.01", "9999999999.99")] public decimal? ImporteEsperado { get; init; }
}
public sealed record PlanCartaqConsulta(string Codigo, decimal Inscripcion, decimal Anualidad, decimal ImporteAlta,
    int DuracionAnios, int PorcentajePagoRecarga, bool ContratacionHabilitada, bool SoloPruebas, string Activacion)
{ public string Moneda => "MXN"; public bool CobroRecurrente => false; }
public sealed record CotizacionCartaqConsulta(Guid ClientePersonaId, string NumeroCliente, TipoContratacionCartaq Tipo,
    decimal Inscripcion, decimal Anualidad, decimal Total, EntornoClip Entorno, Guid? ContratacionAnteriorId);
public sealed record ContratacionCartaqConsulta(Guid Id, Guid UsuarioId, Guid ClientePersonaId, TipoContratacionCartaq Tipo,
    EstadoContratacionCartaq Estado, decimal Inscripcion, decimal Anualidad, decimal Total, EntornoClip Entorno,
    Guid Version, DateTime CreadoEnUtc, DateTime? PagoConfirmadoEnUtc, DateOnly? InicioPropuesto, DateOnly? FinPropuestoExclusivo,
    DateTime? PagoEfectuadoEnUtc, string MotivoPendiente, DateTime? RevisionAprobadaEnUtc=null, Guid? RevisadoPorId=null);

public sealed class AprobarRevisionCartaq { public Guid Version {get;init;} }
public sealed class RegularizarCartaq
{
    public Guid IdOperacion {get;init;}
    [JsonRequired] public bool InscripcionCubierta {get;init;}
    [Required,StringLength(500,MinimumLength=3)] public string Motivo {get;init;}="";
}
public sealed class GuardarConfiguracionCartaq
{
    public Guid Version {get;init;}
    [Range(typeof(decimal),"0.01","9999999999.99")] public decimal? TarifaBaseRecarga {get;init;}
    [StringLength(100)] public string? UnidadRecarga {get;init;}
}
public sealed record ConfiguracionCartaqConsulta(Guid Version,decimal? TarifaBaseRecarga,string? UnidadRecarga,decimal? TarifaSocioRecarga,bool CobroEnLinea=false);
