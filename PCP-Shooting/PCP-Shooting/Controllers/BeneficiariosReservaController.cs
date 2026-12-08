using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "PerfilActivo"), Route("api/reservas")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BeneficiariosReservaController(IBeneficiariosReservaService beneficiarios) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("{id:guid}/beneficiarios")]
    public Task<BeneficiariosReservaConsulta> Consultar(Guid id, CancellationToken ct) => beneficiarios.ConsultarAsync(Actor, id, false, ct);
    [HttpPut("{id:guid}/beneficiarios")]
    public Task<BeneficiariosReservaConsulta> Asignar(Guid id, AsignarBeneficiariosReserva datos, CancellationToken ct) => beneficiarios.AsignarAsync(Actor, id, false, datos, ct);
    [HttpGet("administracion/{id:guid}/beneficiarios"), Authorize(Policy = "OperacionReservas")]
    public Task<BeneficiariosReservaConsulta> ConsultarAdministrativa(Guid id, CancellationToken ct) => beneficiarios.ConsultarAsync(Actor, id, true, ct);
    [HttpPut("administracion/{id:guid}/beneficiarios"), Authorize(Policy = "OperacionReservas")]
    public Task<BeneficiariosReservaConsulta> AsignarAdministrativa(Guid id, AsignarBeneficiariosReserva datos, CancellationToken ct) => beneficiarios.AsignarAsync(Actor, id, true, datos, ct);
}
