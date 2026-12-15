using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Domain.Interfaces;
public interface ILlegadasService
{
    Task<QrReservaConsulta> QrAsync(Guid usuario,Guid reserva,CancellationToken ct);
    Task<LlegadaConsulta> ConsultarAsync(Guid actor,Guid reserva,CancellationToken ct);
    Task<LlegadaConsulta> LeerQrAsync(Guid actor,string qr,CancellationToken ct);
    Task<LlegadaConsulta> RegistrarAsync(Guid actor,Guid reserva,RegistrarAsistencia datos,bool ausencia,CancellationToken ct);
}

// La implementación de producción valida documento oficial y firmas revisadas de TODOS los participantes.
// No existe parámetro del cliente ni bandera de configuración que omita esa comprobación.
public interface IResponsivasReserva
{
    bool Disponible => false;
    Task<bool> DisponibleAsync(CancellationToken ct)=>Task.FromResult(Disponible);
    Task<bool> CompletasAsync(Guid reserva,CancellationToken ct);
}
public sealed class ResponsivasReservaPendientes : IResponsivasReserva
{
    public Task<bool> CompletasAsync(Guid reserva,CancellationToken ct)=>Task.FromResult(false);
}
