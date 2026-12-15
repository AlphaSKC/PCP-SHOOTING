namespace PCP_Shooting.Persistence.Models;

public sealed class OperacionEvento
{
    public Guid Id {get;set;}
    public Guid EventoId {get;set;}
    public int Cupo {get;set;}
    public decimal PrecioPorPersona {get;set;}
    public int EdadMinima {get;set;}
    public bool AceptaMenores {get;set;}
    public int LimiteGrupo {get;set;}
    public int ApartadoMinutos {get;set;}
    public bool InscripcionesAbiertas {get;set;}
    public bool Cancelado {get;set;}
    public Guid Version {get;set;}=Guid.NewGuid();
}
public sealed class BloqueoEvento
{
    public Guid Id {get;set;}
    public Guid EventoId {get;set;}
    public Guid BloqueoId {get;set;}
}
public sealed class InscripcionEvento
{
    public Guid Id {get;set;}
    public Guid EventoId {get;set;}
    public Guid EventoOriginalId {get;set;}
    public Guid UsuarioId {get;set;}
    public EntornoClip Entorno {get;set;}
    public int Cantidad {get;set;}
    public decimal PrecioPorPersona {get;set;}
    public decimal Total {get;set;}
    public DateTime CreadoEnUtc {get;set;}
    public DateTime VenceEnUtc {get;set;}
    public DateTime? PagoConfirmadoEnUtc {get;set;}
    public Guid Version {get;set;}=Guid.NewGuid();
    public string SolicitudHash {get;set;}="";
}
public sealed class ParticipanteEvento
{
    public Guid Id {get;set;}
    public Guid InscripcionId {get;set;}
    public Guid ClientePersonaId {get;set;}
    public string NumeroCliente {get;set;}="";
    public string Nombre {get;set;}="";
    public DateOnly Nacimiento {get;set;}
    public Guid? TutorUsuarioId {get;set;}
    public DateTime? AsistenciaEnUtc {get;set;}
    public Guid? RegistradoPorId {get;set;}
}
public sealed class PagoEvento
{
    public Guid Id {get;set;}
    public Guid InscripcionId {get;set;}
    public decimal Importe {get;set;}
    public EntornoClip Entorno {get;set;}
    public EstadoPago Estado {get;set;}
    public string? ReferenciaExterna {get;set;}
    public DateTime CreadoEnUtc {get;set;}
    public DateTime? ConfirmadoEnUtc {get;set;}
}
public sealed class MovimientoEvento
{
    public Guid Id {get;set;}
    public Guid EventoId {get;set;}
    public Guid ActorId {get;set;}
    public string Accion {get;set;}="";
    public string SolicitudHash {get;set;}="";
    public string Motivo {get;set;}="";
    public DateTime RegistradoEnUtc {get;set;}
    public System.Text.Json.JsonElement Resultado {get;set;}
}
