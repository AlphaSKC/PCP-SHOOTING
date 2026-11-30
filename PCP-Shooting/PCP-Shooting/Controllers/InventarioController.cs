using PCP_Shooting.Security;
using PCP_Shooting.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;

namespace PCP_Shooting.Controllers;

[Authorize(Policy = "OperacionPedidos")]
[ServiceFilter(typeof(AccesoAlimentosFilter))]
[ApiController]
[Route("api/inventario")]
public sealed class InventarioController(IInventarioService inventario, IUsuariosService usuarios) : ControllerBase
{
    [HttpGet("{productoId:guid}/opciones")]
    public async Task<ActionResult<IReadOnlyList<OpcionProductoConsulta>>> Opciones(Guid productoId,
        [FromServices] IOpcionesProductoService opciones,CancellationToken ct)=>
        Ok((await opciones.ConsultarAsync(productoId,ct)).Opciones);
    [HttpGet("{productoId:guid}/tallas")]
    public async Task<ActionResult<IReadOnlyList<ExistenciaTalla>>> Tallas(Guid productoId, CancellationToken ct) =>
        Ok(await inventario.ConsultarTallasAsync(productoId, ct));

    [HttpGet("movimientos"), Authorize(Policy = "Administrador")]
    public async Task<ActionResult<PaginaConsulta<MovimientoConsulta>>> Movimientos(
        [FromQuery] FiltroMovimientosInventario filtro, CancellationToken ct) =>
        Ok(await inventario.ListarMovimientosAsync(filtro, ct));

    [HttpGet("{productoId:guid}/existencia")]
    public async Task<ActionResult<long>> ConsultarExistencia(Guid productoId, CancellationToken cancellationToken)
    {
        var usuario = usuarios.ObtenerActual(User);
        if (usuario is null) return Unauthorized();


        return Ok(await inventario.ConsultarExistenciaAsync(productoId, cancellationToken));
    }

    [HttpGet("{productoId:guid}/movimientos")]
    public async Task<ActionResult<IReadOnlyList<MovimientoConsulta>>> ConsultarHistorial(
        Guid productoId, CancellationToken cancellationToken)
    {
        var usuario = usuarios.ObtenerActual(User);
        if (usuario is null) return Unauthorized();


        return Ok(await inventario.ConsultarHistorialAsync(productoId, cancellationToken));
    }
    [HttpPost("{productoId:guid}/movimientos")]
    public async Task<ActionResult<EscrituraResultado>> Registrar(
        Guid productoId, RegistrarMovimiento datos,
        [FromServices] IEscriturasService escrituras, CancellationToken cancellationToken) =>
        Ok(await escrituras.RegistrarMovimientoAsync(productoId, datos, cancellationToken));

    [HttpGet("alertas")]
    public async Task<ActionResult<PaginaConsulta<AlertaInventario>>> Alertas(
        [FromQuery] FiltroAlertasInventario filtro, CancellationToken ct) =>
        Ok(await inventario.ConsultarAlertasAsync(filtro, ct));

    [HttpPut("{productoId:guid}/minimo")]
    public async Task<ActionResult<EscrituraResultado>> ConfigurarMinimo(
        Guid productoId, ConfigurarStockMinimo datos, [FromServices] IEscriturasService escrituras, CancellationToken ct) =>
        Ok(await escrituras.ConfigurarStockMinimoAsync(productoId, datos, ct));

    [HttpGet]
    public async Task<ActionResult<PaginaConsulta<ExistenciaProducto>>> Listar(
        [FromQuery] FiltroInventario filtro, CancellationToken ct) =>
        Ok(await inventario.ListarAsync(filtro, ct));

}
