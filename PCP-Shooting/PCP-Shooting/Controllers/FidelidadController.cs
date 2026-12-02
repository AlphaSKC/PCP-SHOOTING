using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Controllers;

[ApiController,Route("api/fidelidad"),Authorize(Policy="PerfilActivo")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class FidelidadController(IFidelidadService servicio,IUsuariosService usuarios) : ControllerBase
{
    [HttpGet("yo")]public Task<TarjetaFidelidadConsulta> Yo(CancellationToken ct)
    {var actor=usuarios.ObtenerActual(User)?.Id??throw new OperacionException(401,"Inicia sesión.");return servicio.ConsultarAsync(actor,actor,false,ct);}
}
[ApiController,Route("api/administracion/fidelidad"),Authorize(Policy="Administrador")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ConfiguracionFidelidadController(IFidelidadService servicio,IUsuariosService usuarios) : ControllerBase
{
    private Guid Actor=>usuarios.ObtenerActual(User)?.Id??throw new OperacionException(401,"Inicia sesión.");
    [HttpGet]public Task<ConfiguracionFidelidadConsulta> Consultar(CancellationToken ct)=>servicio.ConfiguracionAsync(Actor,ct);
    [HttpPut]public Task<ConfiguracionFidelidadConsulta> Guardar(GuardarConfiguracionFidelidad datos,CancellationToken ct)=>servicio.GuardarConfiguracionAsync(Actor,datos,ct);
}
[ApiController,Route("api/administracion/fidelidad/clientes/{usuarioId:guid}"),Authorize(Policy="OperacionPedidos")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class TarjetasFidelidadController(IFidelidadService servicio,IUsuariosService usuarios) : ControllerBase
{
    private Guid Actor=>usuarios.ObtenerActual(User)?.Id??throw new OperacionException(401,"Inicia sesión.");
    [HttpGet]public Task<TarjetaFidelidadConsulta> Consultar(Guid usuarioId,CancellationToken ct)=>servicio.ConsultarAsync(Actor,usuarioId,true,ct);
    [HttpPost("ajustes"),Authorize(Policy="Administrador")]public Task<TarjetaFidelidadConsulta> Ajustar(Guid usuarioId,AjustarFidelidad datos,CancellationToken ct)=>servicio.AjustarAsync(Actor,usuarioId,datos,ct);
    [HttpPost("canjes")]public Task<TarjetaFidelidadConsulta> Canjear(Guid usuarioId,CanjearFidelidad datos,CancellationToken ct)=>servicio.CanjearAsync(Actor,usuarioId,datos,ct);
}
