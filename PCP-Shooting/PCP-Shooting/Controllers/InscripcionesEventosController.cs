using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
namespace PCP_Shooting.Controllers;

[ApiController,Route("api"),Authorize(Policy="PerfilActivo")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class InscripcionesEventosController(InscripcionesEventosService eventos) : ControllerBase
{
    private Guid Actor=>Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("eventos/{evento:guid}/operacion"),AllowAnonymous]
    public async Task<object> Publico(Guid evento,CancellationToken ct)
    {
        var c=await eventos.ConsultarOperacionAsync(evento,false,ct);
        return new {c.EventoId,c.Titulo,c.InicioUtc,c.FinUtc,c.Version,c.Cupo,c.PrecioPorPersona,c.EdadMinima,c.AceptaMenores,c.LimiteGrupo,c.ApartadoMinutos,c.InscripcionesAbiertas,c.Cancelado,c.Disponibles};
    }
    [HttpGet("administracion/eventos/{evento:guid}/operacion"),Authorize(Policy="OperacionReservas")]
    public Task<OperacionEventoConsulta> Gestion(Guid evento,CancellationToken ct)=>eventos.ConsultarOperacionAsync(evento,true,ct);
    [HttpPut("administracion/eventos/{evento:guid}/operacion"),Authorize(Policy="Administrador")]
    public Task<OperacionEventoConsulta> Configurar(Guid evento,ConfigurarOperacionEvento datos,CancellationToken ct)=>eventos.ConfigurarAsync(Actor,evento,datos,ct);
    [HttpPost("eventos/{evento:guid}/inscripciones")]
    public Task<InscripcionEventoConsulta> Crear(Guid evento,CrearInscripcionEvento datos,CancellationToken ct)=>eventos.CrearAsync(Actor,evento,datos,ct);
    [HttpGet("inscripciones-eventos")]
    public Task<PaginaConsulta<InscripcionEventoConsulta>> Propias([FromQuery]FiltroPagina filtro,CancellationToken ct)=>eventos.ListarAsync(Actor,null,false,filtro,ct);
    [HttpGet("inscripciones-eventos/{id:guid}")]
    public Task<InscripcionEventoConsulta> Consultar(Guid id,CancellationToken ct)=>eventos.ConsultarAsync(Actor,id,false,ct);
    [HttpGet("administracion/eventos/{evento:guid}/inscripciones"),Authorize(Policy="OperacionReservas")]
    public Task<PaginaConsulta<InscripcionEventoConsulta>> Listar(Guid evento,[FromQuery]FiltroPagina filtro,CancellationToken ct)=>eventos.ListarAsync(Actor,evento,true,filtro,ct);
    [HttpGet("administracion/inscripciones-eventos/{id:guid}"),Authorize(Policy="OperacionReservas")]
    public Task<InscripcionEventoConsulta> Detalle(Guid id,CancellationToken ct)=>eventos.ConsultarAsync(Actor,id,true,ct);
    [HttpGet("inscripciones-eventos/{id:guid}/qr")]
    public Task<IReadOnlyList<QrEventoConsulta>> Qr(Guid id,CancellationToken ct)=>eventos.QrAsync(Actor,id,ct);
    [HttpPost("administracion/eventos/{evento:guid}/asistencia"),Authorize(Policy="OperacionReservas")]
    public Task<InscripcionEventoConsulta> Asistencia(Guid evento,AsistenciaEventoDatos datos,CancellationToken ct)=>eventos.AsistenciaAsync(Actor,evento,datos,ct);
    [HttpPost("administracion/eventos/{evento:guid}/cancelacion"),Authorize(Policy="Administrador")]
    public Task<OperacionEventoConsulta> Cancelar(Guid evento,CambiarEvento datos,CancellationToken ct)=>eventos.CambiarAsync(Actor,evento,datos,true,ct);
    [HttpPost("administracion/eventos/{evento:guid}/reprogramacion"),Authorize(Policy="Administrador")]
    public Task<OperacionEventoConsulta> Reprogramar(Guid evento,CambiarEvento datos,CancellationToken ct)=>eventos.CambiarAsync(Actor,evento,datos,false,ct);
    [HttpPost("administracion/inscripciones-eventos/{id:guid}/traslado"),Authorize(Policy="Administrador")]
    public Task<InscripcionEventoConsulta> Trasladar(Guid id,TrasladarInscripcionEvento datos,CancellationToken ct)=>eventos.TrasladarAsync(Actor,id,datos,ct);
}
