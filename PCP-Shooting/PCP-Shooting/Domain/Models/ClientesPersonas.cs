using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
namespace PCP_Shooting.Domain.Models;

[JsonConverter(typeof(JsonStringEnumConverter<TipoClientePersona>))]
public enum TipoClientePersona { Adulto=0,Menor=1 }
public sealed class GuardarClientePropio
{
    public Guid IdOperacion { get; init; }
    public Guid? Version { get; init; }
    [Required] public DateOnly? Nacimiento { get; init; }
}
public sealed class CrearMenorCliente
{
    public Guid IdOperacion { get; init; }
    [Required,StringLength(150,MinimumLength=1)] public string Nombre { get; init; }="";
    [Required] public DateOnly? Nacimiento { get; init; }
}
public sealed class EditarMenorCliente
{
    public Guid IdOperacion { get; init; }
    public Guid Version { get; init; }
    [Required,StringLength(150,MinimumLength=1)] public string Nombre { get; init; }="";
    [Required] public DateOnly? Nacimiento { get; init; }
    [JsonRequired] public bool Activo { get; init; }
}
public sealed record ClientePersonaConsulta(Guid Id,string NumeroCliente,TipoClientePersona Tipo,string Nombre,DateOnly? Nacimiento,
    Guid? UsuarioId,Guid? TutorUsuarioId,bool Activo,Guid Version,DateTime CreadoEnUtc);
public sealed record BeneficiarioClienteConsulta(Guid Id,string NumeroCliente,TipoClientePersona Tipo,string Nombre);
