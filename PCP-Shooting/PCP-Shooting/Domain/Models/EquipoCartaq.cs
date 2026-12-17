using System.ComponentModel.DataAnnotations;

namespace PCP_Shooting.Domain.Models;

public sealed record RegistrarEquipoCartaq(Guid IdOperacion,
    [Required, StringLength(80)] string Identificador, [Required, StringLength(200)] string Descripcion);

public sealed record DeclararEquipoCartaq(Guid IdOperacion, Guid EquipoId, Guid? Version = null);

public sealed record RevisarEquipoCartaq(Guid IdOperacion, Guid Version,
    [Required] bool? Coincide, [Required] bool? CumpleCondicion);

public sealed record EquipoCartaqConsulta(Guid Id, string Identificador, string Descripcion,
    Guid RegistradoPorId, DateTime RegistradoEnUtc);

public sealed record RevisionEquipoCartaqConsulta(Guid Version, Guid ParticipanteId, Guid EquipoId,
    string Estado, bool? Coincide, bool? CumpleCondicion, Guid ActorId, DateTime FechaUtc);
