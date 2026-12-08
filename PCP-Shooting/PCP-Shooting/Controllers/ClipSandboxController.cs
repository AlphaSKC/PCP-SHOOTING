using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Services;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "Administrador"), Route("api/administracion/clip-sandbox")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClipSandboxController(ClipSandboxService clip) : ControllerBase
{
    [HttpGet("pagos/{id:guid}")]
    public Task<ConsultaClipSandbox> Consultar(Guid id, CancellationToken ct) => clip.ConsultarAsync(id, ct);
}
