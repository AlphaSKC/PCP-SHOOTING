using System.Text.Json;

namespace PCP_Shooting.Persistence.Models;

public sealed class LoteImportacionProductos
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public required string SolicitudHash { get; set; }
    public DateTime CreadoEnUtc { get; set; }
    public JsonElement Resultado { get; set; }
}
