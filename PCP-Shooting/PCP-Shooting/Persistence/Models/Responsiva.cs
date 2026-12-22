namespace PCP_Shooting.Persistence.Models;

public sealed class DocumentoResponsiva
{
    public Guid Id {get;set;}
    public string AplicaA {get;set;}="General";
    public string? Lugar {get;set;}
    public string CodigoVersion {get;set;}="";
    public string Titulo {get;set;}="";
    public string TextoMarkdown {get;set;}="";
    public string TextoHash {get;set;}="";
    public bool EsOficial {get;set;}
    public string? ReferenciaAprobacionCliente {get;set;}
    public Guid CreadoPorId {get;set;}
    public DateTime CreadoEnUtc {get;set;}
    public string SolicitudHash {get;set;}="";
}
public sealed class ConfiguracionResponsivas
{
    public Guid Id {get;set;}=new("145d61dc-d138-413d-89e1-0fc6d41b4976");
    public Guid? DocumentoMenoresId {get;set;}
    public Guid? DocumentoActivoId {get;set;}
    public Guid Version {get;set;}=Guid.NewGuid();
    public Guid ActualizadoPorId {get;set;}
    public DateTime ActualizadoEnUtc {get;set;}
}
public sealed class ExpedienteResponsiva
{
    // Cada tipo queda fijado al registrar su primera firma. DocumentoId corresponde a adultos.
    public Guid? DocumentoMenoresId {get;set;}
    public Guid Id {get;set;}
    public Guid? DocumentoId {get;set;}
    public DateTime CreadoEnUtc {get;set;}
}
public sealed class ResponsivaFirmada
{
    public Guid Id {get;set;}
    public Guid DocumentoId {get;set;}
    public Guid ExpedienteId {get;set;}
    public Guid ParticipanteId {get;set;}
    public Guid ClientePersonaId {get;set;}
    public Guid FirmanteId {get;set;}
    public int Secuencia {get;set;}
    public string NumeroCliente {get;set;}="";
    public string NombreParticipante {get;set;}="";
    public DateOnly NacimientoParticipante {get;set;}
    public int EdadParticipante {get;set;}
    public string NombreFirmante {get;set;}="";
    public DateOnly NacimientoFirmante {get;set;}
    public bool EsTutor {get;set;}
    public string NombrePaquete {get;set;}="";
    public DateOnly FechaReserva {get;set;}
    public TimeOnly HoraReserva {get;set;}
    public string ZonaHoraria {get;set;}="";
    public DateTime FirmadoEnUtc {get;set;}
    public System.Text.Json.JsonElement? Datos {get;set;}
    public System.Text.Json.JsonElement Trazos {get;set;}
    public string FirmaHash {get;set;}="";
    public string VinculoHash {get;set;}="";
    public string EvidenciaHash {get;set;}="";
    public string SolicitudHash {get;set;}="";
}
public sealed class RevisionResponsiva
{
    public Guid Id {get;set;}
    public Guid FirmaId {get;set;}
    public Guid ActorId {get;set;}
    public bool Aprobada {get;set;}
    public string? Motivo {get;set;}
    public DateTime RevisadoEnUtc {get;set;}
    public string SolicitudHash {get;set;}="";
}
public sealed class CambioDocumentoResponsiva
{
    public Guid Id {get;set;}
    public Guid ReservaId {get;set;}
    public Guid DocumentoAnteriorId {get;set;}
    public Guid DocumentoNuevoId {get;set;}
    public Guid ActorId {get;set;}
    public DateTime RegistradoEnUtc {get;set;}
    public string SolicitudHash {get;set;}="";
}
