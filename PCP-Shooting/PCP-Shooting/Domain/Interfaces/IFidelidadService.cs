using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Domain.Interfaces;

public interface IFidelidadService
{
    // Participa en la transacción de llegada; no abre ni confirma una transacción propia.
    Task RegistrarVisitaAsync(Guid actor,PCP_Shooting.Persistence.Models.ReservaWeb reserva,CancellationToken ct);
    Task<ConfiguracionFidelidadConsulta> ConfiguracionAsync(Guid actor,CancellationToken ct);
    Task<ConfiguracionFidelidadConsulta> GuardarConfiguracionAsync(Guid actor,GuardarConfiguracionFidelidad datos,CancellationToken ct);
    Task<TarjetaFidelidadConsulta> ConsultarAsync(Guid actor,Guid usuario,bool operativa,CancellationToken ct);
    Task<TarjetaFidelidadConsulta> AjustarAsync(Guid actor,Guid usuario,AjustarFidelidad datos,CancellationToken ct);
    Task<TarjetaFidelidadConsulta> CanjearAsync(Guid actor,Guid usuario,CanjearFidelidad datos,CancellationToken ct);
}
