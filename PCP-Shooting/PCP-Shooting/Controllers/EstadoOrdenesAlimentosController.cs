using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Controllers;

[ApiController,AllowAnonymous,Route("api/ordenes-alimentos/estado")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class EstadoOrdenesAlimentosController(IOptions<OrdenesAlimentosOptions> opciones) : ControllerBase
{
    [HttpGet]
    public EstadoOrdenesAlimentos Consultar()=>new(opciones.Value.OrdenesHabilitadas);
}
