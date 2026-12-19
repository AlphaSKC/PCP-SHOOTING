namespace PCP_Shooting.Persistence.Models;

public sealed class ExtraPaquete
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PaqueteId { get; set; }
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public string? Grupo { get; set; }
    public bool PorDefecto { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public Guid? ProductoId { get; set; }
}

public sealed class ExtraReserva
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ParticipanteId { get; set; }
    public ParticipanteReserva Participante { get; set; } = null!;
    public Guid ExtraId { get; set; }
    public Guid? ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public string? Grupo { get; set; }
    public decimal Precio { get; set; }
    public int Cantidad { get; set; }
    public bool EnClub { get; set; }
    public Guid? ActorId { get; set; }
    public string? Metodo { get; set; }
    public string? Referencia { get; set; }
    public DateTime CreadoEnUtc { get; set; }
}
