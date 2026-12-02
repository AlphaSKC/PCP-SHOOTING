using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Controllers;

[ApiController,Authorize(Policy="PerfilActivo"),Route("api/reservas")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class LlegadasController(ILlegadasService llegadas) : ControllerBase
{
    private Guid Actor=>Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("{id:guid}/qr")]
    public Task<QrReservaConsulta> Qr(Guid id,CancellationToken ct)=>llegadas.QrAsync(Actor,id,ct);
    [HttpGet("administracion/{id:guid}/llegada"),Authorize(Policy="OperacionReservas")]
    public Task<LlegadaConsulta> Consultar(Guid id,CancellationToken ct)=>llegadas.ConsultarAsync(Actor,id,ct);
    [HttpPost("administracion/leer-qr"),Authorize(Policy="OperacionReservas")]
    public Task<LlegadaConsulta> Leer(LeerQrReserva datos,CancellationToken ct)=>llegadas.LeerQrAsync(Actor,datos.Qr,ct);
    [HttpPost("administracion/{id:guid}/llegada"),Authorize(Policy="OperacionReservas")]
    public Task<LlegadaConsulta> Registrar(Guid id,RegistrarAsistencia datos,CancellationToken ct)=>llegadas.RegistrarAsync(Actor,id,datos,false,ct);
    [HttpPost("administracion/{id:guid}/llegada/no-asistio"),Authorize(Policy="OperacionReservas")]
    public Task<LlegadaConsulta> Ausencia(Guid id,RegistrarAsistencia datos,CancellationToken ct)=>llegadas.RegistrarAsync(Actor,id,datos,true,ct);
}
