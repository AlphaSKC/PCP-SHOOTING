using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Domain.Interfaces;

public interface IBeneficiariosReservaService
{
    Task<BeneficiariosReservaConsulta> ConsultarAsync(Guid actor, Guid reservaId, bool administracion, CancellationToken ct);
    Task<BeneficiariosReservaConsulta> AsignarAsync(Guid actor, Guid reservaId, bool administracion, AsignarBeneficiariosReserva datos, CancellationToken ct);
}
