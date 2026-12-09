using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "PerfilActivo"), Route("api/fidelidad/paquetes")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SellosPaquetesController(ISellosPaquetesService sellos) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("yo")]
    public Task<SaldoSellosPaquetesConsulta> Propio([FromQuery] FiltroPagina filtro, CancellationToken ct) => sellos.PropioAsync(Actor, filtro, ct);
    [HttpGet("menores/{id:guid}")]
    public Task<SaldoSellosPaquetesConsulta> Menor(Guid id, [FromQuery] FiltroPagina filtro, CancellationToken ct) => sellos.ConsultarAsync(Actor, id, false, filtro, ct);
    [HttpGet("/api/administracion/fidelidad/paquetes/clientes/{id:guid}"), Authorize(Policy = "OperacionReservas")]
    public Task<SaldoSellosPaquetesConsulta> Operativa(Guid id, [FromQuery] FiltroPagina filtro, CancellationToken ct) => sellos.ConsultarAsync(Actor, id, true, filtro, ct);
    [HttpPost("/api/administracion/fidelidad/paquetes/pagos/{id:guid}/conciliacion"), Authorize(Policy = "Administrador")]
    public Task<AcreditacionSellosConsulta> Conciliar(Guid id, CancellationToken ct) => sellos.ConciliarAsync(Actor, id, ct);
}
