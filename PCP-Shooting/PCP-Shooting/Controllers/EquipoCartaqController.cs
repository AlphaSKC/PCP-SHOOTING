using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "OperacionReservas")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EquipoCartaqController(EquipoCartaqService equipos) : ControllerBase
{
    private const string Registro = "/api/administracion/cartaq/beneficiarios/{persona:guid}/equipos";
    private const string Visita = "/api/reservas/administracion/{reserva:guid}/participantes/{participante:guid}/equipo";
    private Guid Actor => Guid.Parse(User.FindFirstValue("sub")!);

    [HttpGet(Registro)]
    public Task<IReadOnlyList<EquipoCartaqConsulta>> Listar(Guid persona, CancellationToken ct) =>
        equipos.ListarAsync(Actor, persona, ct);

    [HttpPost(Registro)]
    public Task<EquipoCartaqConsulta> Registrar(Guid persona, RegistrarEquipoCartaq datos, CancellationToken ct) =>
        equipos.RegistrarAsync(Actor, persona, datos, ct);

    [HttpGet(Visita)]
    public Task<IReadOnlyList<RevisionEquipoCartaqConsulta>> Historial(Guid reserva, Guid participante, CancellationToken ct) =>
        equipos.HistorialAsync(Actor, reserva, participante, ct);

    [HttpPost(Visita)]
    public Task<RevisionEquipoCartaqConsulta> Declarar(Guid reserva, Guid participante, DeclararEquipoCartaq datos, CancellationToken ct) =>
        equipos.DeclararAsync(Actor, reserva, participante, datos, ct);

    [HttpPost(Visita + "/revision")]
    public Task<RevisionEquipoCartaqConsulta> Revisar(Guid reserva, Guid participante, RevisarEquipoCartaq datos, CancellationToken ct) =>
        equipos.RevisarAsync(Actor, reserva, participante, datos, ct);
}
