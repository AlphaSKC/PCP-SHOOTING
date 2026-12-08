using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Services;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "PerfilActivo"), Route("api")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClipCheckoutController(ClipCheckoutService pagos, IUsuariosService usuarios) : ControllerBase
{
    [HttpPost("{tipo}/{destino:guid}/checkout/clip")]
    public async Task<ActionResult<EstadoPagoClip>> Crear(string tipo, Guid destino, CrearPagoClip datos, CancellationToken ct)
    {
        var usuario = usuarios.ObtenerActual(User); if (usuario is null) return Unauthorized();
        return Ok(await pagos.CrearAsync(usuario.Id, tipo, destino, datos, ct));
    }

    [HttpGet("{tipo}/{destino:guid}/checkout/clip")]
    public async Task<ActionResult<EstadoPagoClip?>> Actual(string tipo, Guid destino, CancellationToken ct)
    {
        var usuario = usuarios.ObtenerActual(User); if (usuario is null) return Unauthorized();
        return Ok(await pagos.ActualAsync(usuario.Id, tipo, destino, ct));
    }

    [HttpGet("pagos/clip/{id:guid}")]
    public async Task<ActionResult<EstadoPagoClip>> Consultar(Guid id, CancellationToken ct)
    {
        var usuario = usuarios.ObtenerActual(User); if (usuario is null) return Unauthorized();
        return Ok(await pagos.ConsultarAsync(usuario.Id, id, false, ct));
    }

    public sealed record RecuperarPago(Guid PaymentId);
    [HttpPost("administracion/clip/intentos/{id:guid}/recuperacion"), Authorize(Policy = "Administrador")]
    public Task<EstadoPagoClip> Recuperar(Guid id, RecuperarPago datos, CancellationToken ct) =>
        pagos.ConsultarAsync(Guid.Empty, id, true, ct, datos.PaymentId);
}
