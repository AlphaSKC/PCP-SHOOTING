using System.Text.Json.Serialization;

namespace PCP_Shooting.Domain.Models;

public sealed record CampoResponsiva(string Clave, string Etiqueta, bool Obligatorio, int MaxLength);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ContactoEmergencia(string? Nombre, string? Telefono, string? Parentesco);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DatosResponsiva(string? Lugar = null, string? AlergiasMedicamentos = null,
    string? Parentesco = null, string? Telefono = null, string? IdentificacionTipo = null,
    string? IdentificacionFolio = null, ContactoEmergencia? ContactoEmergencia = null);
