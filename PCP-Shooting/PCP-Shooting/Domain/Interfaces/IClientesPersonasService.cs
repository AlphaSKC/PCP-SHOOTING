using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Domain.Interfaces;

public interface IClientesPersonasService
{
    Task<ClientePersonaConsulta?> PropioAsync(Guid actor,CancellationToken ct);
    Task<ClientePersonaConsulta> GuardarPropioAsync(Guid actor,GuardarClientePropio datos,CancellationToken ct);
    Task<PaginaConsulta<ClientePersonaConsulta>> MenoresAsync(Guid actor,Guid tutor,bool administracion,FiltroPagina filtro,CancellationToken ct);
    Task<ClientePersonaConsulta?> MenorAsync(Guid actor,Guid menor,bool administracion,CancellationToken ct);
    Task<ClientePersonaConsulta> CrearMenorAsync(Guid actor,Guid tutor,bool administracion,CrearMenorCliente datos,CancellationToken ct);
    Task<ClientePersonaConsulta> EditarMenorAsync(Guid actor,Guid menor,bool administracion,EditarMenorCliente datos,CancellationToken ct);
    Task<BeneficiarioClienteConsulta?> BeneficiarioAsync(Guid actor,string numero,CancellationToken ct);
}

public interface IMatriculasClientes { string Generar(); }
