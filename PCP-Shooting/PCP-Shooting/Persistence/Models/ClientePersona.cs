using System.Text.Json;
namespace PCP_Shooting.Persistence.Models;

// Persona beneficiaria; no es una identidad de Supabase Auth ni concede roles.
public sealed class ClientePersona
{
    public Guid Id { get; set; }
    public string NumeroCliente { get; set; } = "";
    public Guid? UsuarioId { get; set; }
    public PerfilUsuario? Usuario { get; set; }
    public Guid? TutorUsuarioId { get; set; }
    public PerfilUsuario? Tutor { get; set; }
    public string? NombreMenor { get; set; }
    public DateOnly? Nacimiento { get; set; }
    public bool Activo { get; set; } = true;
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTime CreadoEnUtc { get; set; }
}

public sealed class OperacionClientePersona
{
    public Guid Id { get; set; }
    public Guid ClienteId { get; set; }
    public Guid ActorId { get; set; }
    public string SolicitudHash { get; set; } = "";
    public JsonElement Resultado { get; set; }
    public DateTime FechaUtc { get; set; }
}
