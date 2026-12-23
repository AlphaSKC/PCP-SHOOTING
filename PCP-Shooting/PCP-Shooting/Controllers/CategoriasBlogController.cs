using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Controllers;

public sealed class DatosCategoriaBlog
{
    [Required, StringLength(100)] public required string Nombre { get; init; }
    [Required, StringLength(120), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public required string Slug { get; init; }
    [Range(0, int.MaxValue)] public int? Orden { get; init; }
    public bool? Activa { get; init; }
    public Guid? Version { get; init; }
}

[ApiController]
[Authorize(Policy = "Administrador")]
[Route("api/administracion/blog/categorias")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CategoriasBlogController(PcpShootingDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<CategoriaArticuloBlog[]> Listar(CancellationToken ct) =>
        db.Set<CategoriaArticuloBlog>().AsNoTracking().OrderBy(c => c.Orden).ThenBy(c => c.Nombre).ThenBy(c => c.Id).ToArrayAsync(ct);

    [HttpPost]
    public Task<ActionResult<CategoriaArticuloBlog>> Crear(DatosCategoriaBlog datos, CancellationToken ct) =>
        Guardar(null, datos, ct);

    [HttpPut("{id:guid}")]
    public Task<ActionResult<CategoriaArticuloBlog>> Actualizar(Guid id, DatosCategoriaBlog datos, CancellationToken ct) =>
        Guardar(id, datos, ct);

    private async Task<ActionResult<CategoriaArticuloBlog>> Guardar(Guid? id, DatosCategoriaBlog datos, CancellationToken ct)
    {
        var tabla = db.Set<CategoriaArticuloBlog>();
        var categoria = id.HasValue ? await tabla.SingleOrDefaultAsync(c => c.Id == id, ct)
            : new CategoriaArticuloBlog { Id = Guid.NewGuid(), Nombre = "", Slug = "" };
        if (categoria is null) return NotFound();
        if (id.HasValue && datos.Version is null) throw new ValidationException("Se requiere la versión actual.");
        if (id.HasValue && datos.Version != categoria.Version) throw new OperacionException(409, "La categoría cambió.");
        if (await tabla.AnyAsync(c => c.Slug == datos.Slug && c.Id != categoria.Id, ct))
            throw new OperacionException(409, "El slug ya está registrado.");
        categoria.Nombre = datos.Nombre.Trim();
        categoria.Slug = datos.Slug;
        categoria.Activa = datos.Activa ?? categoria.Activa;
        categoria.Orden = datos.Orden ?? categoria.Orden;
        categoria.Version = Guid.NewGuid();
        if (!id.HasValue) tabla.Add(categoria);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new OperacionException(409, "La categoría cambió."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new OperacionException(409, "El slug ya está registrado."); }
        return id.HasValue ? Ok(categoria) : StatusCode(201, categoria);
    }
}
