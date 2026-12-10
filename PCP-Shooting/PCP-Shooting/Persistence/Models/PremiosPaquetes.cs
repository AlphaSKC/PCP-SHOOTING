using System.Text.Json;

namespace PCP_Shooting.Persistence.Models;

public sealed class PremioPaquete
{
    public Guid Id { get; set; }
    public Guid ClientePersonaId { get; set; }
    public Guid PaqueteId { get; set; }
    public string CodigoPaquete { get; set; } = "";
    public string NombrePaquete { get; set; } = "";
    public int SellosRequeridos { get; set; } = 10;
    public bool EsPrueba { get; set; }
    public DateTime GeneradoEnUtc { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public CanjePremioPaquete? Canje { get; set; }
}
public sealed class ConsumoSellosPremio
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PremioId { get; set; }
    public PremioPaquete Premio { get; set; } = null!;
    public Guid LoteId { get; set; }
    public int Cantidad { get; set; }
}
public sealed class CanjePremioPaquete
{
    public Guid Id { get; set; }
    public Guid PremioId { get; set; }
    public Guid ReservaId { get; set; }
    public Guid ActorId { get; set; }
    public string SolicitudHash { get; set; } = "";
    public DateTime CreadoEnUtc { get; set; }
    public JsonElement Resultado { get; set; }
}
