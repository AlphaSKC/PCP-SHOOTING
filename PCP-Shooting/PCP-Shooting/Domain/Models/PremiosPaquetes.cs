using System.ComponentModel.DataAnnotations;
namespace PCP_Shooting.Domain.Models;

public sealed class CanjearPremioPaquete
{
    public Guid IdOperacion { get; init; }
    public Guid Version { get; init; }
    public Guid LineaId { get; init; }
    [Required] public DateOnly? Fecha { get; init; }
    [Required] public TimeOnly? Hora { get; init; }
    // Declaración de nacimiento, contrastada con el perfil cuando ya está registrada.
    [Required] public DateOnly? Nacimiento { get; init; }
    public DateOnly? TutorNacimiento { get; init; }
}
public sealed record PremioPaqueteConsulta(Guid Id, Guid ClientePersonaId, Guid PaqueteId, string CodigoPaquete,
    string NombrePaquete, int SellosRequeridos, bool EsPrueba, DateTime GeneradoEnUtc, Guid Version, Guid? ReservaId, DateTime? CanjeadoEnUtc);
public sealed record CanjePremioConsulta(Guid PremioId, ReservaWebConsulta Reserva);
