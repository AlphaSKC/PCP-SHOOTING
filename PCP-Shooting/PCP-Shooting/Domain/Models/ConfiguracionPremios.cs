using System.ComponentModel.DataAnnotations;

namespace PCP_Shooting.Domain.Models;

public sealed record ConfiguracionPremiosConsulta(int SellosRequeridos, Guid? PaquetePremioId,
    string? NombrePaquetePremio, bool PremiosHabilitados, bool CanjesHabilitados, Guid Version, string? TextoPremio = null);

public sealed record ActualizarConfiguracionPremios([Range(1, int.MaxValue)] int SellosRequeridos,
    Guid? PaquetePremioId, bool PremiosHabilitados, bool CanjesHabilitados, Guid Version, string? TextoPremio = null);
