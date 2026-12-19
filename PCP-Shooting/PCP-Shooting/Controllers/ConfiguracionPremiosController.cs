using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "Administrador"), Route("api/administracion/fidelidad/configuracion")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ConfiguracionPremiosController(ConfiguracionPremiosService configuracion) : ControllerBase
{
    [HttpGet]
    public Task<ConfiguracionPremiosConsulta> Leer(CancellationToken ct) => configuracion.LeerAsync(ct);

    [HttpPut]
    public Task<ConfiguracionPremiosConsulta> Actualizar(ActualizarConfiguracionPremios datos, CancellationToken ct) =>
        configuracion.ActualizarAsync(datos, ct);
}
