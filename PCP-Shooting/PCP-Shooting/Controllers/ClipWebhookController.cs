using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PCP_Shooting.Domain.Services;
namespace PCP_Shooting.Controllers;

[ApiController, AllowAnonymous, Route("api/webhooks/clip"), EnableRateLimiting("ClipWebhook")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClipWebhookController(ClipWebhookService webhook) : ControllerBase
{
    [HttpPost("{id:guid}"), RequestSizeLimit(2048)]
    public async Task<IActionResult> Recibir(Guid id, [FromQuery] string? token, NotificacionClip aviso, CancellationToken ct)
    {
        if (Request.Query["token"].Count != 1) return NotFound();
        await webhook.RecibirAsync(id, token, aviso, ct);
        return Ok();
    }
}
