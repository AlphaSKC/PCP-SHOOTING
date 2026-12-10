using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "PerfilActivo"), Route("api/fidelidad/paquetes/premios")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PremiosPaquetesController(IPremiosPaquetesService premios) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("yo")]
    public Task<PaginaConsulta<PremioPaqueteConsulta>> Propios([FromQuery] FiltroPagina filtro, CancellationToken ct) => premios.ListarAsync(Actor, null, false, filtro, ct);
    [HttpGet("menores/{id:guid}")]
    public Task<PaginaConsulta<PremioPaqueteConsulta>> Menor(Guid id, [FromQuery] FiltroPagina filtro, CancellationToken ct) => premios.ListarAsync(Actor, id, false, filtro, ct);
    [HttpGet("/api/administracion/fidelidad/paquetes/clientes/{id:guid}/premios"), Authorize(Policy = "OperacionReservas")]
    public Task<PaginaConsulta<PremioPaqueteConsulta>> Administrativa(Guid id, [FromQuery] FiltroPagina filtro, CancellationToken ct) => premios.ListarAsync(Actor, id, true, filtro, ct);
    [HttpPost("/api/administracion/fidelidad/paquetes/clientes/{id:guid}/premios/generacion"), Authorize(Policy = "Administrador")]
    public Task<int> Generar(Guid id, CancellationToken ct) => premios.GenerarAdministrativoAsync(Actor, id, ct);
    [HttpPost("{id:guid}/canje")]
    public Task<CanjePremioConsulta> Canjear(Guid id, CanjearPremioPaquete datos, CancellationToken ct) => premios.CanjearAsync(Actor, id, false, datos, ct);
    [HttpPost("/api/administracion/fidelidad/paquetes/premios/{id:guid}/canje"), Authorize(Policy = "OperacionReservas")]
    public Task<CanjePremioConsulta> Mostrador(Guid id, CanjearPremioPaquete datos, CancellationToken ct) => premios.CanjearAsync(Actor, id, true, datos, ct);
}
