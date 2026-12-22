namespace PCP_Shooting.Persistence.Models;

public enum ResultadoCorreoReserva { Aceptado, Vencido, SinDestinatario, Rechazado }

public sealed class CorreoReservaPagada
{
    public bool EsPrueba { get; set; }
    public Guid Id { get; set; }
    public ReservaWeb Reserva { get; set; } = null!;
    public DateTime CreadoEnUtc { get; set; }
    public DateTime ProximoIntentoEnUtc { get; set; }
    public Guid Version { get; set; }
    public string? MensajeJson { get; set; }
    public int Intentos { get; set; }
    public ResultadoCorreoReserva? Resultado { get; set; }
    public DateTime? ProcesadoEnUtc { get; set; }
    public Guid? ProveedorId { get; set; }
}
