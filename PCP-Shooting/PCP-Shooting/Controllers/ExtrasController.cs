using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Controllers;

[ApiController, Authorize(Policy = "OperacionReservas")]
[Route("api/administracion/paquetes/{id:guid}/extras")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExtrasController(PcpShootingDbContext db, ITransaccionesPersistence tx, TimeProvider reloj) : ControllerBase
{
    private async Task<T> Guardar<T>(Func<Task<T>> cambio, CancellationToken ct)
    {
        try
        {
            if (db.Database.IsRelational()) return await tx.EjecutarAsync(cambio, ct);
            var resultado = await cambio();
            await db.SaveChangesAsync(ct);
            return resultado;
        }
        catch (DbUpdateConcurrencyException) { throw new OperacionException(409, "Recarga el paquete."); }
    }

    private async Task<Paquete> Buscar(Guid id, CancellationToken ct) =>
        await db.Paquetes.Include(p => p.Extras).SingleOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new OperacionException(404, "Paquete inexistente.");

    private static ExtrasDocumento Documento(Paquete p) => new(p.Version, p.Extras.OrderBy(e => e.Orden).ThenBy(e => e.Id)
        .Select(e => new ExtraDatos(e.Id, e.Nombre, e.Descripcion, e.Precio, e.Grupo, e.PorDefecto, e.Orden, e.Activo, e.ProductoId)).ToArray());

    [HttpGet]
    public async Task<ExtrasDocumento> Leer(Guid id, CancellationToken ct) => Documento(await Buscar(id, ct));

    [HttpPut, Authorize(Policy = "Administrador")]
    public Task<ExtrasDocumento> Actualizar(Guid id, ExtrasDocumento datos, CancellationToken ct) => Guardar(async () =>
    {
        var paquete = await Buscar(id, ct);
        if (paquete.Version != datos.Version) throw new OperacionException(409, "El paquete cambió. Recarga.");
        var anteriores = paquete.Extras.ToDictionary(e => e.Id);
        foreach (var item in datos.Extras)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Nombre) || item.Precio < 0 || item.Precio > 9999999999.99m ||
                decimal.Round(item.Precio, 2) != item.Precio || item.Orden < 0)
                throw new OperacionException(400, "Datos de extra inválidos.");
            ExtraPaquete extra;
            if (item.Id is Guid clave)
            {
                if (!anteriores.Remove(clave, out var existente)) throw new OperacionException(400, "Extra ajeno o repetido.");
                extra = existente;
            }
            else
            {
                extra = new ExtraPaquete { PaqueteId = id };
                paquete.Extras.Add(extra);
                db.Add(extra);
            }
            extra.Nombre = item.Nombre.Trim();
            extra.Descripcion = item.Descripcion?.Trim();
            extra.Precio = item.Precio;
            extra.Grupo = string.IsNullOrWhiteSpace(item.Grupo) ? null : item.Grupo.Trim();
            extra.PorDefecto = item.PorDefecto;
            extra.Orden = item.Orden;
            extra.Activo = item.Activo;
            extra.ProductoId = item.ProductoId;
        }
        foreach (var anterior in anteriores.Values)
        {
            paquete.Extras.Remove(anterior);
            db.Remove(anterior);
        }
        var productos = paquete.Extras.Where(e => e.ProductoId.HasValue).Select(e => e.ProductoId!.Value).Distinct().ToArray();
        if (productos.Length > 0 && await db.Productos.CountAsync(p => productos.Contains(p.Id), ct) != productos.Length)
            throw new OperacionException(400, "Producto inexistente.");
        if (paquete.Extras.Where(e => e.Activo && e.Grupo != null).GroupBy(e => e.Grupo).Any(g => g.Count(e => e.PorDefecto) != 1))
            throw new OperacionException(400, "Selecciona una opción predeterminada por grupo activo.");
        paquete.Version = Guid.NewGuid();
        paquete.ActualizadoEnUtc = reloj.GetUtcNow().UtcDateTime;
        return Documento(paquete);
    }, ct);

    [HttpPost("/api/reservas/administracion/{id:guid}/extras")]
    public Task<ExtraDetalle> Cobrar(Guid id, CobroExtra datos, CancellationToken ct) => Guardar(async () =>
    {
        if (datos.IdOperacion == Guid.Empty || datos.Cantidad <= 0 || datos.Metodo is not ("Tarjeta" or "Transferencia"))
            throw new OperacionException(400, "Indica operación, cantidad y método de cobro válidos.");
        var actor = Guid.Parse(User.FindFirstValue("sub")!);
        var reserva = await db.ReservasWeb.Include(r => r.Participantes).SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new OperacionException(404, "Reserva inexistente.");
        var persona = reserva.Participantes.SingleOrDefault(p => p.Id == datos.ParticipanteId)
            ?? throw new OperacionException(404, "Participante inexistente.");
        var previo = await db.Set<ExtraReserva>().SingleOrDefaultAsync(e => e.Id == datos.IdOperacion, ct);
        if (previo != null)
        {
            if (!previo.EnClub || previo.ActorId != actor || previo.ParticipanteId != persona.Id || previo.ExtraId != datos.ExtraId ||
                previo.Cantidad != datos.Cantidad || previo.Metodo != datos.Metodo || previo.Referencia != datos.Referencia.Trim())
                throw new OperacionException(409, "Operación ya utilizada.");
            return Detalle(previo);
        }
        if (reserva.PagoConfirmadoEnUtc == null || reserva.EsCanjePremio || reserva.EstadoAsistencia != EstadoAsistenciaReserva.Pendiente)
            throw new OperacionException(409, "Se requiere una reserva pagada con asistencia pendiente.");
        var extra = await db.Set<ExtraPaquete>().SingleOrDefaultAsync(e => e.PaqueteId == reserva.PaqueteId &&
            e.Id == datos.ExtraId && e.Activo && e.Precio > 0, ct) ?? throw new OperacionException(409, "Extra no disponible.");
        var usados = persona.Extras.Where(e => e.ExtraId == extra.Id || extra.Grupo != null && e.Grupo == extra.Grupo && e.Precio > 0)
            .Sum(e => (long)e.Cantidad);
        if (usados + datos.Cantidad > persona.CantidadPaquetes) throw new OperacionException(409, "Cantidad excedida.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var cobro = ExtrasReservaService.Crear(extra, datos.Cantidad, ahora);
        cobro.Id = datos.IdOperacion;
        cobro.ActorId = actor;
        cobro.Metodo = datos.Metodo;
        cobro.Referencia = datos.Referencia.Trim();
        cobro.EnClub = true;
        cobro.ParticipanteId = persona.Id;
        UnidadesReserva.Importe(reserva.Total + reserva.Participantes.SelectMany(p => p.Extras)
            .Where(e => e.EnClub).Sum(e => e.Precio * e.Cantidad) + extra.Precio * datos.Cantidad, 1);
        var liberar = 0;
        if (extra.Grupo != null)
        {
            var restantes = datos.Cantidad;
            foreach (var gratis in persona.Extras.Where(e => e.Grupo == extra.Grupo && e.Precio == 0).ToList())
            {
                var sustituir = Math.Min(restantes, gratis.Cantidad);
                if (gratis.ProductoId == extra.ProductoId) liberar += sustituir;
                restantes -= sustituir;
                gratis.Cantidad -= sustituir;
                if (gratis.Cantidad == 0) db.Remove(gratis);
                if (restantes == 0) break;
            }
        }
        await ExtrasReservaService.ValidarStock(db, reserva, [cobro], ahora, ct, liberar);
        db.Add(cobro);
        return Detalle(cobro);
    }, ct);

    private static ExtraDetalle Detalle(ExtraReserva e) => new(e.ExtraId, e.Nombre, e.Precio, e.Cantidad, e.EnClub);
}
