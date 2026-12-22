using PCP_Shooting.Persistence.Models;
using System.ComponentModel.DataAnnotations;

namespace PCP_Shooting.Domain.Models;

public sealed class CrearReservaMostrador
{
    public bool AceptaReglamento { get; init; }
    public Guid IdOperacion { get; init; }
    public Guid ClienteId { get; init; }
    public Guid PaqueteId { get; init; }
    [Required] public DateOnly? Fecha { get; init; }
    [Required] public TimeOnly? Hora { get; init; }
    [Required, MinLength(1), MaxLength(15)] public List<ParticipanteReservaDatos> Participantes { get; init; } = new();
}

public sealed record ReservaAdministrativaResumen(Guid Id, Guid ClienteId, string NombreCliente, string? TelefonoCliente,
    string NombrePaquete, DateOnly Fecha, TimeOnly Hora, DateTime InicioUtc, decimal Total, EstadoReservaWeb Estado,
    int CantidadParticipantes, EstadoAsistenciaReserva EstadoAsistencia=EstadoAsistenciaReserva.Pendiente, bool EsCanjePremio=false,
    string? CorreoCliente=null, DateTime? LiberadoEnUtc=null);

public sealed record ReservaAdministrativaConsulta(Guid Id, Guid ClienteId, string NombreCliente, string? TelefonoCliente,
    Guid PaqueteId, string CodigoPaquete, string NombrePaquete, DateOnly Fecha, TimeOnly Hora, string ZonaHoraria,
    DateTime InicioUtc, DateTime FinActividadUtc, DateTime FinOcupacionUtc, DateTime VencePagoEnUtc, DateTime CreadoEnUtc,
    decimal PrecioPorPersona, decimal Total, EstadoReservaWeb Estado, IReadOnlyList<ParticipanteAdministrativaConsulta> Participantes, EstadoAsistenciaReserva EstadoAsistencia=EstadoAsistenciaReserva.Pendiente, Guid VersionBeneficiarios=default, bool EsCanjePremio=false,
    string? CorreoCliente=null, DateTime? LiberadoEnUtc=null, DateTime? ReglamentoAceptadoEnUtc=null,
    Guid? ReglamentoAceptadoPorId=null, string? ReglamentoUrl=null);

public sealed record ParticipanteAdministrativaConsulta(Guid LineaId, int NumeroLinea, string Nombre, DateOnly Nacimiento,
    string? TutorNombre, DateOnly? TutorNacimiento, Guid? ClientePersonaId=null, string? NumeroCliente=null, int CantidadPaquetes=1,
    decimal? PrecioUnitario = null, decimal? Subtotal = null, bool AplicaTarifaCartaq = false, Guid? ParticipanteId = null, ExtraDetalle[]? Extras = null);

public sealed class FiltroReservasAdministrativas : FiltroPagina
{
    [EnumDataType(typeof(EstadoAsistenciaReserva))] public EstadoAsistenciaReserva? EstadoAsistencia { get; init; }
    public DateOnly? Fecha { get; init; }
    [EnumDataType(typeof(EstadoReservaWeb))] public EstadoReservaWeb? Estado { get; init; }
}

public sealed class FiltroClientesMostrador : FiltroPagina, IValidatableObject
{
    [Required, StringLength(150, MinimumLength = 2)] public string Busqueda { get; init; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Busqueda) || Busqueda.Trim().Length < 2)
            yield return new ValidationResult("Indica al menos dos caracteres de nombre o teléfono.", [nameof(Busqueda)]);
    }
}

public sealed record ClienteMostradorConsulta(Guid Id, string Nombre, string? Telefono);
