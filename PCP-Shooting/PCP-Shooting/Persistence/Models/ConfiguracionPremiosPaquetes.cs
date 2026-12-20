namespace PCP_Shooting.Persistence.Models;

public sealed class ConfiguracionPremiosPaquetes
{
    public Guid Id { get; set; } = Guid.Parse("bc3016a4-3d3b-46fd-9a6c-350000000001");
    public int SellosRequeridos { get; set; } = 10;
    public string? TextoPremio { get; set; }
    public Guid? PaquetePremioId { get; set; }
    public bool PremiosHabilitados { get; set; }
    public bool CanjesHabilitados { get; set; }
    public Guid Version { get; set; }
}
