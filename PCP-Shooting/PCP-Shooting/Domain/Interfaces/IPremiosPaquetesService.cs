using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Domain.Interfaces;
public interface IPremiosPaquetesService
{
    Task GenerarAsync(Guid persona, CancellationToken ct);
    Task<int> GenerarAdministrativoAsync(Guid actor, Guid persona, CancellationToken ct);
    Task<PaginaConsulta<PremioPaqueteConsulta>> ListarAsync(Guid actor, Guid? persona, bool operativa, FiltroPagina filtro, CancellationToken ct);
    Task<CanjePremioConsulta> CanjearAsync(Guid actor, Guid premio, bool operativa, CanjearPremioPaquete datos, CancellationToken ct);
}
