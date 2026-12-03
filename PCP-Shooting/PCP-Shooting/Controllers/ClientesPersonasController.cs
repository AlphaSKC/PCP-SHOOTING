using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
namespace PCP_Shooting.Controllers;

[ApiController,Authorize(Policy="PerfilActivo"),Route("api/clientes")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ClientesPersonasController(IClientesPersonasService clientes) : ControllerBase
{
    private Guid Actor=>Guid.Parse(User.FindFirstValue("sub")!);
    [HttpGet("yo")]
    public async Task<IActionResult> Propio(CancellationToken ct)=>await clientes.PropioAsync(Actor,ct) is {} p?Ok(p):NotFound();
    [HttpPut("yo")]
    public Task<ClientePersonaConsulta> Guardar(GuardarClientePropio datos,CancellationToken ct)=>clientes.GuardarPropioAsync(Actor,datos,ct);
    [HttpGet("yo/menores")]
    public Task<PaginaConsulta<ClientePersonaConsulta>> Listar([FromQuery]FiltroPagina filtro,CancellationToken ct)=>clientes.MenoresAsync(Actor,Actor,false,filtro,ct);
    [HttpGet("yo/menores/{id:guid}")]
    public async Task<IActionResult> Menor(Guid id,CancellationToken ct)=>await clientes.MenorAsync(Actor,id,false,ct) is {} p?Ok(p):NotFound();
    [HttpPost("yo/menores")]
    public async Task<IActionResult> Crear(CrearMenorCliente datos,CancellationToken ct)
    {var p=await clientes.CrearMenorAsync(Actor,Actor,false,datos,ct);return CreatedAtAction(nameof(Menor),new{id=p.Id},p);}
    [HttpPut("yo/menores/{id:guid}")]
    public Task<ClientePersonaConsulta> Editar(Guid id,EditarMenorCliente datos,CancellationToken ct)=>clientes.EditarMenorAsync(Actor,id,false,datos,ct);
    [HttpGet("beneficiarios/{numero}")]
    public async Task<IActionResult> Beneficiario([RegularExpression("^[1-9][0-9]{8}$")]string numero,CancellationToken ct)=>await clientes.BeneficiarioAsync(Actor,numero,ct) is {} p?Ok(p):NotFound();

    [HttpGet("administracion/tutores/{id:guid}/menores"),Authorize(Policy="OperacionReservas")]
    public Task<PaginaConsulta<ClientePersonaConsulta>> ListarAdministrativa(Guid id,[FromQuery]FiltroPagina filtro,CancellationToken ct)=>clientes.MenoresAsync(Actor,id,true,filtro,ct);
    [HttpGet("administracion/menores/{id:guid}"),Authorize(Policy="OperacionReservas")]
    public async Task<IActionResult> ConsultarAdministrativa(Guid id,CancellationToken ct)=>await clientes.MenorAsync(Actor,id,true,ct) is {} p?Ok(p):NotFound();
    [HttpPost("administracion/tutores/{id:guid}/menores"),Authorize(Policy="OperacionReservas")]
    public async Task<IActionResult> CrearAdministrativa(Guid id,CrearMenorCliente datos,CancellationToken ct)
    {var p=await clientes.CrearMenorAsync(Actor,id,true,datos,ct);return CreatedAtAction(nameof(ConsultarAdministrativa),new{id=p.Id},p);}
    [HttpPut("administracion/menores/{id:guid}"),Authorize(Policy="OperacionReservas")]
    public Task<ClientePersonaConsulta> EditarAdministrativa(Guid id,EditarMenorCliente datos,CancellationToken ct)=>clientes.EditarMenorAsync(Actor,id,true,datos,ct);
}
