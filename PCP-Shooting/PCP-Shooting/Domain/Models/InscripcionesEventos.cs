using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Models;

public sealed class ConfigurarOperacionEvento
{
    public Guid Version {get;init;}
    [JsonRequired,Range(1,100000)] public int Cupo {get;init;}
    [JsonRequired,Range(typeof(decimal),"0.01","99999999.99")] public decimal PrecioPorPersona {get;init;}
    [JsonRequired,Range(0,120)] public int EdadMinima {get;init;}
    [JsonRequired] public bool AceptaMenores {get;init;}
    [JsonRequired,Range(1,100)] public int LimiteGrupo {get;init;}
    [JsonRequired,Range(1,9)] public int ApartadoMinutos {get;init;}
    [JsonRequired] public bool InscripcionesAbiertas {get;init;}
    [Required,MaxLength(15)] public Guid[] LineasIds {get;init;}=[];
}
public sealed class CrearInscripcionEvento
{
    public Guid IdOperacion {get;init;}
    public Guid VersionEvento {get;init;}
    [Required,Range(typeof(decimal),"0.01","9999999999.99")] public decimal? ImporteEsperado {get;init;}
    [Required,MinLength(1),MaxLength(100)] public string[] NumerosCliente {get;init;}=[];
}
public sealed class CambiarEvento
{
    public Guid IdOperacion {get;init;}
    public Guid Version {get;init;}
    [Required,StringLength(500,MinimumLength=3)] public string Motivo {get;init;}="";
    public DateTimeOffset? InicioUtc {get;init;}
    public DateTimeOffset? FinUtc {get;init;}
}
public sealed class TrasladarInscripcionEvento
{
    public Guid IdOperacion {get;init;}
    public Guid Version {get;init;}
    public Guid EventoDestinoId {get;init;}
    public Guid VersionDestino {get;init;}
    [Required,StringLength(500,MinimumLength=3)] public string Motivo {get;init;}="";
}
public sealed class AsistenciaEventoDatos
{
    public Guid IdOperacion {get;init;}
    [Required,StringLength(2048)] public string Qr {get;init;}="";
}
public sealed record OperacionEventoConsulta(Guid EventoId,Guid Version,int Cupo,decimal PrecioPorPersona,int EdadMinima,bool AceptaMenores,int LimiteGrupo,int ApartadoMinutos,bool InscripcionesAbiertas,bool Cancelado,int Disponibles,int PersonasPagadas,int PersonasApartadas,int Asistencias,decimal ImporteCobrado,EntornoClip Entorno,IReadOnlyList<Guid> LineasIds,string Titulo,DateTime InicioUtc,DateTime FinUtc);
public sealed record ParticipanteEventoConsulta(Guid Id,string NumeroCliente,string Nombre,DateTime? AsistenciaEnUtc);
public sealed record InscripcionEventoConsulta(Guid Id,Guid EventoId,Guid EventoOriginalId,Guid UsuarioId,EntornoClip Entorno,Guid Version,decimal Total,int Cantidad,DateTime CreadoEnUtc,DateTime VenceEnUtc,DateTime? PagoConfirmadoEnUtc,string Estado,IReadOnlyList<ParticipanteEventoConsulta> Participantes,string TituloEvento,DateTime InicioUtc,DateTime FinUtc);
public sealed record QrEventoConsulta(Guid ParticipanteId,string Qr);
