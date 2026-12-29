using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;

namespace PCP_Shooting.Controllers;

[ApiController,AllowAnonymous,Route("api/ordenes-alimentos/estado")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class EstadoOrdenesAlimentosController(IOptions<OrdenesAlimentosOptions> opciones, IOptions<ClipSandboxOptions> clip) : ControllerBase
{
    [HttpGet]
    public EstadoOrdenesAlimentos Consultar()=>new(opciones.Value.OrdenesHabilitadas,
        opciones.Value.OrdenesHabilitadas && opciones.Value.PagoEnLinea && clip.Value.Enabled && clip.Value.CheckoutEnabled);
}
