namespace PCP_Shooting.Persistence.Models;

// Declaración administrativa de inscripción anterior; no inventa un pago ni modifica la vigencia original.
public sealed class RegularizacionCartaq
{
    public Guid Id {get;set;}
    public Guid ClientePersonaId {get;set;}
    public Guid MembresiaAnteriorId {get;set;}
    public EntornoClip Entorno {get;set;}
    public bool InscripcionCubierta {get;set;}
    public Guid ActorId {get;set;}
    public DateTime RegistradoEnUtc {get;set;}
    public DateOnly InicioVigencia {get;set;}
    public DateOnly FinVigenciaExclusivo {get;set;}
    public string Motivo {get;set;}="";
}

public sealed class ConfiguracionCartaq
{
    public Guid Id {get;set;}=new("c34fa293-073d-4903-bcd0-70cde0606b90");
    public decimal? TarifaBaseRecarga {get;set;}
    public string? UnidadRecarga {get;set;}
    public Guid Version {get;set;}=Guid.NewGuid();
    public Guid? ActualizadoPorId {get;set;}
    public DateTime? ActualizadoEnUtc {get;set;}
}
