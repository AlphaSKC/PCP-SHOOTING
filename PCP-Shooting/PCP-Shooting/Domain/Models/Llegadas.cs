using System.ComponentModel.DataAnnotations;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Models;

public sealed record RegistrarAsistencia(Guid IdOperacion, Guid Version, [StringLength(2048)] string? Qr=null);
public sealed record LeerQrReserva([Required,StringLength(2048)] string Qr);
public sealed record QrReservaConsulta(Guid ReservaId,string Contenido);
public sealed record LlegadaConsulta(Guid ReservaId,Guid Version,EstadoAsistenciaReserva EstadoAsistencia,bool Pagada,
    DateTime InicioUtc,DateTime DesdeLlegadaUtc,DateTime HastaLlegadaUtc,bool ResponsivasCompletas,
    string? Bloqueo,DateTime? RegistradaEnUtc,bool LlegadaConQr,TarjetaFidelidadConsulta? Fidelidad=null,bool EquipoPropioCompleto=true);
