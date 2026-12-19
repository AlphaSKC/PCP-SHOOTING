using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class ExtrasReservaService
{
    private sealed record Uso(Guid Producto, DateTime Inicio, DateTime Fin, int Cantidad);

    private static async Task<Func<Guid, DateTime, DateTime, long>> Existencias(PcpShootingDbContext db,
        Guid[] ids, DateTime inicio, DateTime fin, DateTime ahora, CancellationToken ct)
    {
        if (ids.Length == 0) return (_, _, _) => 0;
        var stock = await db.Productos.Where(p => p.Activo && ids.Contains(p.Id))
            .Select(p => new { p.Id, Total = db.MovimientosInventario.Where(m => m.ProductoId == p.Id)
                .Sum(m => (long)m.VariacionCantidad) }).ToDictionaryAsync(p => p.Id, p => p.Total, ct);
        var usos = await db.Set<ExtraReserva>().Where(x => x.ProductoId.HasValue && ids.Contains(x.ProductoId.Value))
            .Select(x => new { Extra = x, Reserva = x.Participante.Reserva })
            .Where(x => x.Reserva.InicioUtc < fin && x.Reserva.FinOcupacionUtc > inicio &&
                x.Reserva.EstadoAsistencia != EstadoAsistenciaReserva.NoAsistio &&
                (x.Reserva.PagoConfirmadoEnUtc != null || x.Reserva.LiberadoEnUtc == null && x.Reserva.VencePagoEnUtc > ahora ||
                 x.Reserva.Pagos.Any(p => p.Estado == EstadoPago.Pendiente || p.ConciliacionEnCurso)))
            .Select(x => new Uso(x.Extra.ProductoId!.Value, x.Reserva.InicioUtc, x.Reserva.FinOcupacionUtc, x.Extra.Cantidad))
            .ToListAsync(ct);
        return (id, desde, hasta) => Math.Max(0, stock.GetValueOrDefault(id) -
            usos.Where(u => u.Producto == id && u.Inicio < hasta && u.Fin > desde).Sum(u => (long)u.Cantidad));
    }

    public static async Task Disponibilidad(PcpShootingDbContext db, Guid paquete, List<TurnoDisponibilidad> turnos,
        DateTime ahora, CancellationToken ct)
    {
        if (turnos.Count == 0) return;
        var extras = await db.Set<ExtraPaquete>().AsNoTracking().Where(e => e.PaqueteId == paquete && e.Activo).ToListAsync(ct);
        var libres = await Existencias(db, extras.Where(e => e.ProductoId.HasValue).Select(e => e.ProductoId!.Value).ToArray(),
            turnos.Min(t => t.InicioUtc), turnos.Max(t => t.FinOcupacionUtc), ahora, ct);
        for (var i = 0; i < turnos.Count; i++)
        {
            var turno = turnos[i];
            turnos[i] = turno with { Extras = extras.Select(e => new ExtraTurno(e.Id,
                e.ProductoId is Guid id ? libres(id, turno.InicioUtc, turno.FinOcupacionUtc) : null)).ToArray() };
        }
    }

    public static ExtraReserva Crear(ExtraPaquete e, int cantidad, DateTime ahora) => new()
    {
        ExtraId = e.Id, Nombre = e.Nombre, Grupo = e.Grupo, Precio = e.Precio,
        ProductoId = e.ProductoId, Cantidad = cantidad, CreadoEnUtc = ahora
    };

    public static async Task ValidarStock(PcpShootingDbContext db, ReservaWeb reserva, IEnumerable<ExtraReserva> extras,
        DateTime ahora, CancellationToken ct, int liberar = 0)
    {
        var grupos = extras.Where(x => x.ProductoId.HasValue).GroupBy(x => x.ProductoId!.Value).ToArray();
        var libres = await Existencias(db, grupos.Select(g => g.Key).ToArray(), reserva.InicioUtc, reserva.FinOcupacionUtc, ahora, ct);
        if (grupos.Any(g => g.Sum(x => (long)x.Cantidad) > liberar + libres(g.Key, reserva.InicioUtc, reserva.FinOcupacionUtc)))
            throw new OperacionException(409, "Extra agotado en este horario.");
    }

    public static async Task Cotizar(PcpShootingDbContext db, ReservaWeb reserva, IEnumerable<ParticipanteReservaDatos> datos,
        DateTime ahora, CancellationToken ct)
    {
        if (reserva.EsCanjePremio) return;
        var activos = await db.Set<ExtraPaquete>().AsNoTracking().Where(e => e.PaqueteId == reserva.PaqueteId && e.Activo)
            .ToDictionaryAsync(e => e.Id, ct);
        foreach (var persona in reserva.Participantes)
        {
            var seleccion = datos.Single(p => p.LineaId == persona.LineaId).Extras;
            var cantidades = new Dictionary<Guid, int>();
            foreach (var item in seleccion)
            {
                if (!activos.ContainsKey(item.ExtraId) || item.Cantidad < 0 || item.Cantidad > persona.CantidadPaquetes ||
                    !cantidades.TryAdd(item.ExtraId, item.Cantidad))
                    throw new OperacionException(400, "Extra inválido, repetido o fuera de cantidad.");
            }
            foreach (var grupo in activos.Values.Where(e => e.Grupo != null).GroupBy(e => e.Grupo))
            {
                var faltan = persona.CantidadPaquetes - grupo.Sum(e => (long)cantidades.GetValueOrDefault(e.Id));
                if (faltan < 0) throw new OperacionException(400, "Demasiadas opciones para el grupo.");
                var predeterminado = grupo.Single(e => e.PorDefecto).Id;
                cantidades[predeterminado] = cantidades.GetValueOrDefault(predeterminado) + (int)faltan;
            }
            foreach (var (id, cantidad) in cantidades.Where(c => c.Value > 0))
                persona.Extras.Add(Crear(activos[id], cantidad, ahora));
        }
        await ValidarStock(db, reserva, reserva.Participantes.SelectMany(p => p.Extras), ahora, ct);
        reserva.Total = UnidadesReserva.ImporteCotizado(reserva);
    }
}
