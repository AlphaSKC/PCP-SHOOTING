namespace PCP_Shooting.Domain.Models;

public sealed class SellosPaquetesOptions
{
    public bool ModoPaquetes { get; set; }
    public bool Habilitado { get; set; }
    public DateTimeOffset? InicioUtc { get; set; }
    public bool PermitirSandbox { get; set; }
    public bool PremiosHabilitados { get; set; }
    public bool CanjesHabilitados { get; set; }
    public Guid? PaquetePremioId { get; set; }
}
public sealed record LoteSellosConsulta(Guid Id, Guid ReservaId, Guid PagoReservaId, Guid PaqueteId, string CodigoPaquete,
    string NombrePaquete, int Cantidad, int Consumidos, int Disponibles, DateTime ObtenidoEnUtc, DateTime VenceEnUtc, string Estado);
public sealed record SaldoSellosPaquetesConsulta(Guid ClientePersonaId, string NumeroCliente, bool ProgramaHabilitado,
    long TotalObtenidos, long Vigentes, long Vencidos, long Consumidos, PaginaConsulta<LoteSellosConsulta> Historial,
    bool PremiosHabilitados=false, bool CanjesHabilitados=false, int SellosRequeridos=10, Guid? PaquetePremioId=null, string? NombrePaquetePremio=null, string? TextoPremio=null);
public sealed record AcreditacionSellosConsulta(Guid PagoReservaId, bool Acreditado, int Unidades);
