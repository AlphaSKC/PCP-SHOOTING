using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
namespace PCP_Shooting.Controllers;

[ApiController, Route("api/cartaq"), Authorize(Policy = "PerfilActivo")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ContratacionCartaqController(IContratacionCartaqService cartaq) : ControllerBase
{
    [HttpGet("beneficiarios/{persona:guid}/vigencia")]
    public Task<MembresiaVigente?> Vigente(Guid persona,[FromServices]OperacionCartaqService servicio,CancellationToken ct)=>servicio.VigenteAsync(Actor,persona,ct);
    [HttpPost("/api/administracion/cartaq/contrataciones/{id:guid}/revision"),Authorize(Policy="OperacionReservas")]
    public Task<ContratacionCartaqConsulta> Aprobar(Guid id,AprobarRevisionCartaq datos,[FromServices]OperacionCartaqService servicio,CancellationToken ct)=>servicio.AprobarAsync(Actor,id,datos,ct);
    [HttpPost("/api/administracion/cartaq/clientes/{persona:guid}/regularizacion"),Authorize(Policy="Administrador")]
    public Task<PCP_Shooting.Persistence.Models.RegularizacionCartaq> Regularizar(Guid persona,RegularizarCartaq datos,[FromServices]OperacionCartaqService servicio,CancellationToken ct)=>servicio.RegularizarAsync(Actor,persona,datos,ct);
    [HttpGet("recargas"),AllowAnonymous]
    public Task<ConfiguracionCartaqConsulta> Recargas([FromServices]OperacionCartaqService servicio,CancellationToken ct)=>servicio.ConfiguracionAsync(ct);
    [HttpPut("/api/administracion/cartaq/recargas"),Authorize(Policy="Administrador")]
    public Task<ConfiguracionCartaqConsulta> Configurar(GuardarConfiguracionCartaq datos,[FromServices]OperacionCartaqService servicio,CancellationToken ct)=>servicio.GuardarAsync(Actor,datos,ct);
    private Guid Actor => Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("historial")]
    public Task<PaginaConsulta<FilaHistorialCartaq>> HistorialUnificado([FromQuery] FiltroHistorialCartaq filtro,
        [FromServices] HistorialCartaqService servicio, CancellationToken ct) => servicio.ConsultarAsync(Actor, filtro, ct);
    [HttpGet("plan"), AllowAnonymous] public PlanCartaqConsulta Plan() => cartaq.Plan();
    [HttpGet("cotizacion/{persona:guid}")] public Task<CotizacionCartaqConsulta> Cotizar(Guid persona, CancellationToken ct) => cartaq.CotizarAsync(Actor, persona, false, ct);
    [HttpPost("contrataciones")] public Task<ContratacionCartaqConsulta> Crear(CrearContratacionCartaq datos, CancellationToken ct) => cartaq.CrearAsync(Actor, datos, false, ct);
    [HttpGet("contrataciones/{id:guid}")] public Task<ContratacionCartaqConsulta> Consultar(Guid id, CancellationToken ct) => cartaq.ConsultarAsync(Actor, id, false, ct);
    [HttpGet("contrataciones")] public Task<PaginaConsulta<ContratacionCartaqConsulta>> Listar([FromQuery] FiltroPagina filtro, CancellationToken ct) => cartaq.ListarAsync(Actor, null, false, filtro, ct);
    [HttpGet("/api/administracion/cartaq/cotizacion/{persona:guid}"), Authorize(Policy = "OperacionReservas")]
    public Task<CotizacionCartaqConsulta> CotizarAsistida(Guid persona, CancellationToken ct) => cartaq.CotizarAsync(Actor, persona, true, ct);
    [HttpPost("/api/administracion/cartaq/contrataciones"), Authorize(Policy = "OperacionReservas")]
    public Task<ContratacionCartaqConsulta> CrearAsistida(CrearContratacionCartaq datos, CancellationToken ct) => cartaq.CrearAsync(Actor, datos, true, ct);
    [HttpGet("/api/administracion/cartaq/contrataciones/{id:guid}"), Authorize(Policy = "OperacionReservas")]
    public Task<ContratacionCartaqConsulta> ConsultarAsistida(Guid id, CancellationToken ct) => cartaq.ConsultarAsync(Actor, id, true, ct);
    [HttpGet("/api/administracion/cartaq/clientes/{persona:guid}/contrataciones"), Authorize(Policy = "OperacionReservas")]
    public Task<PaginaConsulta<ContratacionCartaqConsulta>> Historial(Guid persona, [FromQuery] FiltroPagina filtro, CancellationToken ct) => cartaq.ListarAsync(Actor, persona, true, filtro, ct);
}
