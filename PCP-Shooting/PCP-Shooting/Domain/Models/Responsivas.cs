using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace PCP_Shooting.Domain.Models;

public sealed class ResponsivasOptions
{
    public bool AdultosRequierenResponsiva { get; set; }
}

public sealed class CrearDocumentoResponsiva
{
    public Guid IdOperacion {get;init;}
    [Required,RegularExpression("^(General|Menores|Adultos)$")] public string AplicaA {get;init;}="General";
    [StringLength(120)] public string? Lugar {get;init;}
    [Required,StringLength(80,MinimumLength=1)] public string CodigoVersion {get;init;}="";
    [Required,StringLength(200,MinimumLength=1)] public string Titulo {get;init;}="";
    [Required,StringLength(60000,MinimumLength=20)] public string TextoMarkdown {get;init;}="";
    [JsonRequired] public bool EsOficial {get;init;}
    [StringLength(500)] public string? ReferenciaAprobacionCliente {get;init;}
}
public sealed class ActivarDocumentoResponsiva {public string? AplicaA {get;init;} public Guid Version {get;init;} public Guid? DocumentoId {get;init;}}
public sealed class CambiarDocumentoResponsiva {public Guid IdOperacion {get;init;} public Guid DocumentoId {get;init;}}
public sealed class PuntoFirma
{
    [JsonRequired,Range(typeof(decimal),"0","600")] public decimal X {get;init;}
    [JsonRequired,Range(typeof(decimal),"0","200")] public decimal Y {get;init;}
}
public sealed class FirmarResponsiva
{
    public Guid IdOperacion {get;init;}
    public Guid DocumentoId {get;init;}
    public DatosResponsiva? Datos {get;init;}
    [JsonRequired] public bool Acepto {get;init;}
    [Required,MinLength(1),MaxLength(32)] public PuntoFirma[][] Trazos {get;init;}=[];
}
public sealed class RevisarResponsiva
{
    public Guid IdOperacion {get;init;}
    [JsonRequired] public bool Aprobada {get;init;}
    [StringLength(500)] public string? Motivo {get;init;}
}
public sealed record DocumentoResponsivaConsulta(Guid Id,string CodigoVersion,string Titulo,string TextoMarkdown,string TextoHash,bool EsOficial,string AplicaA="General",string? Lugar=null);
public sealed record DocumentoResponsivaGestion(DocumentoResponsivaConsulta Documento,string? ReferenciaAprobacionCliente,DateTime CreadoEnUtc,Guid CreadoPorId)
{public Guid Id=>Documento.Id;}
public sealed record DocumentoActivoResponsivaConsulta(Guid Version,DocumentoResponsivaConsulta? Documento,DocumentoResponsivaConsulta? Adultos=null,DocumentoResponsivaConsulta? Menores=null,bool AdultosRequierenResponsiva=false);
public sealed record RevisionResponsivaConsulta(Guid Id,bool Aprobada,string? Motivo,DateTime RevisadoEnUtc,Guid ActorId);
public sealed record ResponsivaFirmadaConsulta(Guid Id,Guid ReservaId,Guid ParticipanteId,int Secuencia,string NombreParticipante,DateOnly NacimientoParticipante,int EdadParticipante,string NumeroCliente,string NombreFirmante,DateOnly NacimientoFirmante,bool EsTutor,string NombrePaquete,DateOnly FechaReserva,TimeOnly HoraReserva,string ZonaHoraria,DateTime FirmadoEnUtc,DocumentoResponsivaConsulta Documento,JsonElement Trazos,string FirmaHash,string EvidenciaHash,RevisionResponsivaConsulta? Revision,DatosResponsiva? Datos=null);
public sealed record EstadoResponsivaParticipante(Guid ParticipanteId,string Nombre,string? NumeroCliente,string Estado,bool PuedeFirmar,bool PuedeConsultar,Guid? FirmaId,DocumentoResponsivaConsulta? Documento,IReadOnlyList<CampoResponsiva> CamposRequeridos);
public sealed record EstadoResponsivasReserva(Guid ReservaId,DocumentoResponsivaConsulta? Documento,bool Completas,string? MotivoBloqueo,IReadOnlyList<EstadoResponsivaParticipante> Participantes);
public sealed record PendienteResponsivaConsulta(Guid ReservaId,Guid ParticipanteId,string NombrePaquete,DateOnly Fecha,TimeOnly Hora);
public sealed record HistorialFirmaResponsivaConsulta(Guid Id,Guid ReservaId,Guid ParticipanteId,int Secuencia,Guid DocumentoId,string CodigoVersion,bool EsOficial,DateTime FirmadoEnUtc,bool? RevisionAprobada);
