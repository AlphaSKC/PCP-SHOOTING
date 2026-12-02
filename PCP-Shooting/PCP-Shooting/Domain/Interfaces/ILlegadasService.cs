using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Domain.Interfaces;
public interface ILlegadasService
{
    Task<QrReservaConsulta> QrAsync(Guid usuario,Guid reserva,CancellationToken ct);
    Task<LlegadaConsulta> ConsultarAsync(Guid actor,Guid reserva,CancellationToken ct);
    Task<LlegadaConsulta> LeerQrAsync(Guid actor,string qr,CancellationToken ct);
    Task<LlegadaConsulta> RegistrarAsync(Guid actor,Guid reserva,RegistrarAsistencia datos,bool ausencia,CancellationToken ct);
}

// El módulo de responsivas sustituirá este adaptador consultando las firmas de TODOS los participantes.
// No existe parámetro del cliente ni bandera de configuración que lo omita.
public interface IResponsivasReserva
{
    bool Disponible => false;
    Task<bool> CompletasAsync(Guid reserva,CancellationToken ct);
}
public sealed class ResponsivasReservaPendientes : IResponsivasReserva
{
    public Task<bool> CompletasAsync(Guid reserva,CancellationToken ct)=>Task.FromResult(false);
}
