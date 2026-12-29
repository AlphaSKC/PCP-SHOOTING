using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed partial class ReportesService
{
    private sealed class Cobro
    {
        public DateTime? Fecha { get; init; }
        public decimal Importe { get; init; }
        public EntornoClip? Entorno { get; init; }
    }

    public async Task<ReporteIngresos> IngresosAsync(FiltroFechas filtro, CancellationToken ct)
    {
        Validar(filtro);
        await using var lectura = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct) : null;

        async Task<IngresoFuente> Sumar(string fuente, IQueryable<Cobro> consulta)
        {
            consulta = consulta.Where(c => c.Fecha != null);
            if (filtro.DesdeUtc.HasValue) consulta = consulta.Where(c => c.Fecha >= filtro.DesdeUtc.Value.UtcDateTime);
            if (filtro.HastaUtc.HasValue) consulta = consulta.Where(c => c.Fecha < filtro.HastaUtc.Value.UtcDateTime);
            var grupos = await consulta.GroupBy(c => c.Entorno)
                .Select(g => new { Entorno = g.Key, Total = g.Sum(c => c.Importe) }).ToArrayAsync(ct);
            decimal Total(EntornoClip? entorno) => grupos.Where(g => g.Entorno == entorno).Sum(g => g.Total);
            return new(fuente, Total(EntornoClip.Production), Total(EntornoClip.Sandbox), Total(null));
        }

        var tienda = db.Pagos.Where(p => p.Estado == EstadoPago.Confirmado).Select(p => new Cobro
        {
            Fecha = p.ConfirmadoEnUtc, Importe = p.Importe,
            Entorno = p.EsClip ? db.IntentosPagoClip.Where(i => i.PedidoId == p.PedidoId && i.AplicadoEnUtc != null)
                .OrderByDescending(i => i.AplicadoEnUtc).ThenBy(i => i.Id).Select(i => (EntornoClip?)i.Entorno).FirstOrDefault()
                : p.EsMercadoPago ? null : EntornoClip.Production
        });
        var reservas = db.PagosReserva.Where(p => p.Estado == EstadoPago.Confirmado).Select(p => new Cobro
        {
            Fecha = p.ConfirmadoEnUtc, Importe = p.Importe,
            Entorno = p.EsPrueba ? EntornoClip.Sandbox : EntornoClip.Production
        });
        var extras = db.Set<ExtraReserva>().Where(e => e.EnClub && e.Participante.Reserva.PagoConfirmadoEnUtc != null)
            .Select(e => new Cobro
            {
                Fecha = e.CreadoEnUtc, Importe = e.Precio * e.Cantidad,
                Entorno = e.Participante.Reserva.Pagos.Any(p => p.Estado == EstadoPago.Confirmado && p.EsPrueba)
                    ? EntornoClip.Sandbox : EntornoClip.Production
            });
        var eventos = db.Set<PagoEvento>().Where(p => p.Estado == EstadoPago.Confirmado)
            .Select(p => new Cobro { Fecha = p.ConfirmadoEnUtc, Importe = p.Importe, Entorno = p.Entorno });
        var cartaq = db.Set<PagoCartaq>().Where(p => p.Estado == EstadoPago.Confirmado)
            .Select(p => new Cobro { Fecha = p.ConfirmadoEnUtc, Importe = p.Importe, Entorno = p.Entorno });
        var alimentos = db.Set<OrdenAlimentos>().Select(o => new Cobro
            { Fecha = o.PagoConfirmadoEnUtc, Importe = o.ImporteConfirmado, Entorno = o.EntornoPago ?? EntornoClip.Production });

        return new([
            await Sumar("Tienda", tienda), await Sumar("Reservas", reservas), await Sumar("ExtrasClub", extras),
            await Sumar("Eventos", eventos), await Sumar("CARTAQ", cartaq), await Sumar("Alimentos", alimentos)
        ]);
    }
}
