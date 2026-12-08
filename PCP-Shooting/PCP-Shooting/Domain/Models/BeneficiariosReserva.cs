using System.ComponentModel.DataAnnotations;

namespace PCP_Shooting.Domain.Models;

public sealed class AsignarBeneficiariosReserva
{
    public Guid IdOperacion { get; init; }
    public Guid Version { get; init; }
    [Required, MinLength(1), MaxLength(15)] public List<AsignacionBeneficiarioReserva> Asignaciones { get; init; } = new();
}
public sealed class AsignacionBeneficiarioReserva
{
    public Guid LineaId { get; init; }
    [Required, RegularExpression("^[1-9][0-9]{8}$")] public string NumeroCliente { get; init; } = "";
}
public sealed record BeneficiarioReservaConsulta(Guid LineaId, Guid? ClientePersonaId, string? NumeroCliente);
public sealed record BeneficiariosReservaConsulta(Guid ReservaId, Guid Version, bool Completos, IReadOnlyList<BeneficiarioReservaConsulta> Asignaciones);
