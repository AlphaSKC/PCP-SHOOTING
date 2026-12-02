using System.Text.Json;
using System.Text.Json.Serialization;

namespace PCP_Shooting.Persistence.Models;

public sealed class ConfiguracionFidelidad
{
    public static readonly Guid IdUnico=Guid.Parse("22ab281e-a9f7-45cc-9ad7-b641a902c149");
    public Guid Id { get; set; }
    public bool Activa { get; set; }
    public int VisitasRequeridas { get; set; }=10;
    public string Recompensa { get; set; }="";
    public long Version { get; set; }=1;
    public DateTime ActualizadoEnUtc { get; set; }
}
public sealed class TarjetaFidelidad
{
    // El Id es el UUID del perfil titular; solo se crea al escribir, nunca al consultar.
    public Guid Id { get; set; }
    public int Sellos { get; set; }
    public long TotalVisitas { get; set; }
    public DateOnly? UltimoDiaSello { get; set; }
    public long Secuencia { get; set; }
    public Guid Version { get; set; }=Guid.NewGuid();
}
[JsonConverter(typeof(JsonStringEnumConverter<TipoMovimientoFidelidad>))]
public enum TipoMovimientoFidelidad { Sello=0,Canje=1,Ajuste=2,Recompensa=3 }
public sealed class MovimientoFidelidad
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Guid ActorId { get; set; }
    public Guid? ReservaId { get; set; }
    public TipoMovimientoFidelidad Tipo { get; set; }
    public int Cambio { get; set; }
    public long Secuencia { get; set; }
    public string Motivo { get; set; }="";
    public DateTime FechaUtc { get; set; }
}
public sealed class RecompensaFidelidad
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string Descripcion { get; set; }="";
    public int VisitasRequeridas { get; set; }
    public DateTime GeneradaEnUtc { get; set; }
    public Guid? HabilitadaEnReservaId { get; set; }
    public DateTime? EntregadaEnUtc { get; set; }
    public Guid? EntregadaPorId { get; set; }
}
public sealed class OperacionFidelidad
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Guid ActorId { get; set; }
    public string SolicitudHash { get; set; }="";
    public JsonElement Resultado { get; set; }
    public DateTime FechaUtc { get; set; }
}
