using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
namespace PCP_Shooting.Controllers;

[ApiController,Route("api"),Authorize(Policy="PerfilActivo")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ResponsivasController(ResponsivasService responsivas) : ControllerBase
{
    private Guid Actor=>Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("responsivas/documento-activo")]
    public Task<DocumentoActivoResponsivaConsulta> Activo(CancellationToken ct)=>responsivas.ActivoAsync(ct);
    [HttpGet("administracion/responsivas/documentos"),Authorize(Policy="Administrador")]
    public Task<PaginaConsulta<DocumentoResponsivaGestion>> Documentos([FromQuery]FiltroPagina filtro,CancellationToken ct)=>responsivas.DocumentosAsync(Actor,filtro,ct);
    [HttpPost("administracion/responsivas/documentos"),Authorize(Policy="Administrador"),RequestSizeLimit(262144)]
    public Task<DocumentoResponsivaGestion> Crear(CrearDocumentoResponsiva datos,CancellationToken ct)=>responsivas.CrearDocumentoAsync(Actor,datos,ct);
    [HttpPut("administracion/responsivas/documento-activo"),Authorize(Policy="Administrador")]
    public Task<DocumentoActivoResponsivaConsulta> Activar(ActivarDocumentoResponsiva datos,CancellationToken ct)=>responsivas.ActivarAsync(Actor,datos,ct);
    [HttpPost("administracion/responsivas/reservas/{reserva:guid}/documento-oficial"),Authorize(Policy="Administrador")]
    public Task<EstadoResponsivasReserva> Oficial(Guid reserva,CambiarDocumentoResponsiva datos,CancellationToken ct)=>responsivas.PasarAOficialAsync(Actor,reserva,datos,ct);
    [HttpGet("responsivas/pendientes")]
    public Task<PaginaConsulta<PendienteResponsivaConsulta>> Pendientes([FromQuery]FiltroPagina filtro,CancellationToken ct)=>responsivas.PendientesAsync(Actor,filtro,ct);
    [HttpGet("reservas/{reserva:guid}/responsivas")]
    public Task<EstadoResponsivasReserva> Estado(Guid reserva,CancellationToken ct)=>responsivas.EstadoAsync(Actor,reserva,ct);
    [HttpGet("reservas/{reserva:guid}/responsivas/firmas")]
    public Task<PaginaConsulta<HistorialFirmaResponsivaConsulta>> Historial(Guid reserva,[FromQuery]FiltroPagina filtro,CancellationToken ct)=>responsivas.HistorialAsync(Actor,reserva,filtro,ct);
    [HttpPost("reservas/{reserva:guid}/responsivas/{participante:guid}/firmas"),RequestSizeLimit(262144)]
    public Task<ResponsivaFirmadaConsulta> Firmar(Guid reserva,Guid participante,FirmarResponsiva datos,CancellationToken ct)=>responsivas.FirmarAsync(Actor,reserva,participante,datos,ct);
    [HttpGet("responsivas/firmas/{id:guid}")]
    public Task<ResponsivaFirmadaConsulta> Firma(Guid id,CancellationToken ct)=>responsivas.ConsultarFirmaAsync(Actor,id,ct);
    [HttpGet("responsivas/firmas/{id:guid}/descarga")]
    public async Task<FileContentResult> Descargar(Guid id,CancellationToken ct)
    {
        var contenido=await responsivas.DescargarAsync(Actor,id,ct);Response.Headers["X-Content-Type-Options"]="nosniff";Response.Headers["Content-Security-Policy"]="default-src 'none'; style-src 'unsafe-inline'; sandbox";
        return File(contenido,"text/html; charset=utf-8",$"responsiva-{id:N}.html");
    }
    [HttpPost("administracion/responsivas/firmas/{id:guid}/revision"),Authorize(Policy="OperacionReservas")]
    public Task<RevisionResponsivaConsulta> Revisar(Guid id,RevisarResponsiva datos,CancellationToken ct)=>responsivas.RevisarAsync(Actor,id,datos,ct);
}
