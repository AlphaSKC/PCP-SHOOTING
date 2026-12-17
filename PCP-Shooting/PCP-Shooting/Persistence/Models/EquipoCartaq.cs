namespace PCP_Shooting.Persistence.Models;

public sealed class EquipoCartaq
{
    public Guid Id { get; set; }
    public Guid ClientePersonaId { get; set; }
    public required string Identificador { get; set; }
    public required string Descripcion { get; set; }
    public Guid RegistradoPorId { get; set; }
    public DateTime RegistradoEnUtc { get; set; }
}

public sealed class RevisionEquipoCartaq
{
    public Guid Id { get; set; }
    public Guid ParticipanteId { get; set; }
    public Guid EquipoId { get; set; }
    public Guid ActorId { get; set; }
    public Guid? VersionAnterior { get; set; }
    public int Secuencia { get; set; }
    public DateTime FechaUtc { get; set; }
    public EntornoClip Entorno { get; set; }
    public bool? Coincide { get; set; }
    public bool? CumpleCondicion { get; set; }
}
