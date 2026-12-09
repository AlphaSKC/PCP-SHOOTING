namespace PCP_Shooting.Persistence.Models;

public sealed class AcreditacionSellosPaquete
{
    // La clave es el PagoReserva: el origen de la acreditación no lo decide el navegador.
    public Guid Id { get; set; }
    public Guid ReservaId { get; set; }
    public int Unidades { get; set; }
    public DateTime PagoConfirmadoEnUtc { get; set; }
    public DateTime AcreditadoEnUtc { get; set; }
    public bool EsPrueba { get; set; }
}

public sealed class LoteSellosPaquete
{
    public Guid Id { get; set; }
    public Guid AcreditacionId { get; set; }
    public AcreditacionSellosPaquete Acreditacion { get; set; } = null!;
    public Guid ParticipanteReservaId { get; set; }
    public Guid ClientePersonaId { get; set; }
    public string NumeroCliente { get; set; } = "";
    public Guid PaqueteId { get; set; }
    public string CodigoPaquete { get; set; } = "";
    public string NombrePaquete { get; set; } = "";
    public int Cantidad { get; set; }
    public int Consumidos { get; set; }
    public DateTime ObtenidoEnUtc { get; set; }
    public DateTime VenceEnUtc { get; set; }
    public string ZonaHoraria { get; set; } = "America/Cancun";
}
