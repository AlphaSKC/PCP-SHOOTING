using System.ComponentModel.DataAnnotations;
namespace PCP_Shooting.Domain.Models;

public sealed record ExtraDatos(Guid? Id, [Required, MaxLength(200)] string Nombre, [MaxLength(2000)] string? Descripcion,
    decimal Precio, [MaxLength(100)] string? Grupo, bool PorDefecto, int Orden, bool Activo, Guid? ProductoId);
public sealed record ExtrasDocumento(Guid Version, [Required, MaxLength(100)] ExtraDatos[] Extras);
public sealed record SeleccionExtra(Guid ExtraId, int Cantidad);
public sealed record ExtraTurno(Guid ExtraId, long? Disponibles);
public sealed record ExtraDetalle(Guid ExtraId, string Nombre, decimal Precio, int Cantidad, bool EnClub);
public sealed record CobroExtra(Guid IdOperacion, Guid ParticipanteId, Guid ExtraId, int Cantidad,
    string Metodo, [Required, MaxLength(200)] string Referencia);
