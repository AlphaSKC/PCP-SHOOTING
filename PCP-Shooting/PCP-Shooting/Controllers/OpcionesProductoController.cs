using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;

namespace PCP_Shooting.Controllers;

[ApiController,Authorize(Policy="Administrador"),Route("api/productos/{id:guid}/opciones")]
public sealed class OpcionesProductoController(IOpcionesProductoService servicio) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<OpcionesProductoGestion>> Consultar(Guid id,CancellationToken ct)=>Ok(await servicio.ConsultarAsync(id,ct));
    [HttpPut] public async Task<ActionResult<OpcionesProductoGestion>> Guardar(Guid id,GuardarOpcionesProducto datos,CancellationToken ct)=>Ok(await servicio.GuardarAsync(id,datos,ct));
}
