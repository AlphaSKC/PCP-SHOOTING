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
    [Range(1, int.MaxValue)] public int? CantidadPaquetes { get; init; }
    public Guid LineaId { get; init; }
    [RegularExpression("^[1-9][0-9]{8}$")] public string? NumeroCliente { get; init; }
    public Guid? ClientePersonaId { get; init; }
}
public sealed record BeneficiarioReservaConsulta(Guid LineaId, Guid? ClientePersonaId, string? NumeroCliente, int CantidadPaquetes=1,
    decimal? PrecioUnitario = null, decimal? Subtotal = null, bool AplicaTarifaCartaq = false);
public sealed record BeneficiariosReservaConsulta(Guid ReservaId, Guid Version, bool Completos,
    IReadOnlyList<BeneficiarioReservaConsulta> Asignaciones, decimal? Total = null);
