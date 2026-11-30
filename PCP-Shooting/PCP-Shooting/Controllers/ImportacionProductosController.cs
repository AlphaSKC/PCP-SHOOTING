using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Controllers;

[ApiController,Authorize(Policy="Administrador"),Route("api/administracion/productos/importacion")]
[RequestSizeLimit(32*1024*1024)]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ImportacionProductosController(IImportacionProductosService servicio,IUsuariosService usuarios) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ImportacionProductosResultado>> Importar([FromBody] IReadOnlyList<FilaImportacionProducto?> filas,
        [FromQuery] bool soloValidar=true,[FromHeader(Name="Idempotency-Key")] string? clave=null,CancellationToken ct=default)
    {
        var actor=usuarios.ObtenerActual(User) ?? throw new OperacionException(401,"Inicia sesión.");
        Guid? id=null;
        if(!soloValidar)
        {
            if(!Guid.TryParse(clave,out var valor) || valor==Guid.Empty) throw new OperacionException(400,"Para aplicar envía Idempotency-Key con un UUID nuevo; conserva la clave al reintentar.");
            id=valor;
        }
        var resultado=await servicio.EjecutarAsync(actor.Id,filas,soloValidar,id,ct);
        return soloValidar || resultado.Aplicado ? Ok(resultado) : UnprocessableEntity(resultado);
    }
}
