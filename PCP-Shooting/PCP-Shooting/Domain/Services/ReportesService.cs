using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed partial class ReportesService(PcpShootingDbContext db, TimeProvider reloj) : IReportesService
{
    public Task<Reporte<EventoReporte>> EventosAsync(FiltroReporteEventos filtro,bool exportar,CancellationToken ct)
    {
        Validar(filtro);
        var consulta=db.Set<Evento>().AsNoTracking();
        if(filtro.DesdeUtc.HasValue) consulta=consulta.Where(e=>e.InicioUtc>=filtro.DesdeUtc.Value.UtcDateTime);
        if(filtro.HastaUtc.HasValue) consulta=consulta.Where(e=>e.InicioUtc<filtro.HastaUtc.Value.UtcDateTime);
        if(filtro.Estado.HasValue) consulta=consulta.Where(e=>e.Estado==filtro.Estado);
        return CrearAsync(consulta.OrderByDescending(e=>e.InicioUtc).ThenBy(e=>e.Id)
            .Select(e=>new EventoReporte(e.Id,e.Titulo,e.Slug,e.InicioUtc,e.FinUtc,e.Estado,db.Set<OperacionEvento>().Where(c=>c.EventoId==e.Id).Select(c=>(int?)c.Cupo).SingleOrDefault())),filtro,exportar,null,ct);
    }

    public async Task<ReporteOrdenesAlimentos> OrdenesAlimentosAsync(FiltroReporteOrdenesAlimentos filtro,bool exportar,CancellationToken ct)
    {
        Validar(filtro);
        var ordenes=db.Set<OrdenAlimentos>().AsNoTracking();
        if(filtro.UsuarioId.HasValue) ordenes=ordenes.Where(o=>o.ClienteId==filtro.UsuarioId);
        if(filtro.EsMostrador.HasValue) ordenes=ordenes.Where(o=>o.EsMostrador==filtro.EsMostrador);
        if(filtro.Pagada.HasValue) ordenes=ordenes.Where(o=>(o.PagoConfirmadoEnUtc!=null)==filtro.Pagada);
        if(filtro.Estado.HasValue) ordenes=ordenes.Where(o=>o.Estado==filtro.Estado);
        if(filtro.MetodoCobro.HasValue) ordenes=ordenes.Where(o=>o.MetodoCobro==filtro.MetodoCobro);
        var fechadas = ordenes.Select(o => new
        {
            o, fecha = filtro.Fecha == FechaReporteAlimentos.Cobro ? o.PagoConfirmadoEnUtc
                : filtro.Fecha == FechaReporteAlimentos.Entrega ? o.EntregadaEnUtc
                : filtro.Fecha == FechaReporteAlimentos.NoRecogido ? o.NoRecogidoEnUtc
                : filtro.Fecha == FechaReporteAlimentos.CierrePorFaltante ? o.CerradaPorFaltanteEnUtc : (DateTime?)o.CreadaEnUtc
        }).Where(x=>x.fecha!=null);
        if(filtro.DesdeUtc.HasValue) fechadas=fechadas.Where(x=>x.fecha>=filtro.DesdeUtc.Value.UtcDateTime);
        if(filtro.HastaUtc.HasValue) fechadas=fechadas.Where(x=>x.fecha<filtro.HastaUtc.Value.UtcDateTime);
        var partidas=fechadas.SelectMany(x=>x.o.Detalles,(x,d)=>new{x.o,x.fecha,d});
        if(filtro.ProductoId.HasValue) partidas=partidas.Where(x=>x.d.ProductoId==filtro.ProductoId);
        // Sumar partidas, no el total de la orden repetido por cada alimento.
        var confirmado=await partidas.Where(x=>x.o.PagoConfirmadoEnUtc!=null).SumAsync(x=>(decimal?)(x.d.Cantidad*x.d.PrecioUnitario),ct)??0m;
        var entregado=await partidas.Where(x=>x.o.Estado==EstadoOrdenAlimentos.Entregado).SumAsync(x=>(decimal?)(x.d.Cantidad*x.d.PrecioUnitario),ct)??0m;
        var pendiente=await partidas.Where(x=>x.o.PagoConfirmadoEnUtc==null && x.o.Estado!=EstadoOrdenAlimentos.NoRecogido
            && x.o.Estado!=EstadoOrdenAlimentos.Vencida && x.o.Estado!=EstadoOrdenAlimentos.CerradaPorFaltante).SumAsync(x=>(decimal?)(x.d.Cantidad*x.d.PrecioUnitario),ct)??0m;
        var unidadesMerma=await partidas.SumAsync(x=>(long?)x.d.CantidadMerma,ct)??0;
        var unidadesReintegradas=await partidas.SumAsync(x=>(long?)x.d.CantidadReintegrada,ct)??0;
        var valorMerma=await partidas.SumAsync(x=>(decimal?)(x.d.CantidadMerma*x.d.PrecioUnitario),ct)??0m;
        var filas=partidas.OrderByDescending(x=>x.fecha).ThenBy(x=>x.o.Id).ThenBy(x=>x.d.Id)
            .Select(x=>new OrdenAlimentosReporte(x.d.Id,x.o.Id,x.o.ClienteId,x.o.NombreRecogida,x.o.EsMostrador,
                x.d.ProductoId,x.d.Sku,x.d.Nombre,x.o.CreadaEnUtc,x.o.Estado,x.o.PagoConfirmadoEnUtc!=null,
                x.o.MetodoCobro,x.o.PagoConfirmadoEnUtc,x.o.EntregadaEnUtc,x.d.Cantidad,x.d.PrecioUnitario,x.d.Cantidad*x.d.PrecioUnitario,
                x.o.NoRecogidoEnUtc,x.d.CantidadMerma,x.d.CantidadReintegrada,x.o.CerradaPorFaltanteEnUtc,x.d.CantidadSinExistencia));
        var pagina=await CrearAsync(filas,filtro,exportar,confirmado,ct);
        return new(pagina.Datos,confirmado,entregado,pendiente,unidadesMerma,unidadesReintegradas,valorMerma);
    }

    public async Task<Reporte<AlimentoReporte>> AlimentosAsync(FiltroReporteAlimentos filtro, bool exportar, CancellationToken ct)
    {
        Validar(filtro);
        var partidas = db.Pedidos.AsNoTracking()
            .Where(p => p.Estado == EstadoPedido.Pagado || p.Estado == EstadoPedido.Recogido);
        if (filtro.UsuarioId.HasValue) partidas = partidas.Where(p => p.UsuarioId == filtro.UsuarioId);
        if (filtro.DesdeUtc.HasValue) partidas = partidas.Where(p => p.CreadoEnUtc >= filtro.DesdeUtc.Value.UtcDateTime);
        if (filtro.HastaUtc.HasValue) partidas = partidas.Where(p => p.CreadoEnUtc < filtro.HastaUtc.Value.UtcDateTime);
        var detalles = partidas.SelectMany(p => p.Detalles).Where(d => d.Producto.Categoria == CategoriaProducto.Alimento);
        if (filtro.ProductoId.HasValue) detalles = detalles.Where(d => d.ProductoId == filtro.ProductoId);
        var confirmado = await detalles.SumAsync(d => (decimal?)(d.Cantidad * d.PrecioUnitario), ct) ?? 0m;
        return await CrearAsync(detalles.OrderByDescending(d => d.Pedido.CreadoEnUtc).ThenBy(d => d.Id)
            .Select(d => new AlimentoReporte(d.Id, d.PedidoId, d.Pedido.UsuarioId,
                db.PerfilesUsuario.Where(u => u.Id == d.Pedido.UsuarioId).Select(u => u.Nombre).FirstOrDefault(),
                d.ProductoId, d.Producto.Sku, d.Producto.Nombre, d.Pedido.CreadoEnUtc, d.Pedido.Estado,
                d.Cantidad, d.PrecioUnitario, d.Cantidad * d.PrecioUnitario)), filtro, exportar, confirmado, ct);
    }

    public async Task<ReporteReservas> ReservasAsync(FiltroReporteReservas filtro, bool exportar, CancellationToken ct)
    {
        Validar(filtro);
        // Indicadores y detalle deben corresponder al mismo corte dentro de esta solicitud.
        await using var lectura=db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct) : null;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var consulta = db.ReservasWeb.AsNoTracking();
        if (filtro.UsuarioId.HasValue) consulta = consulta.Where(r => r.UsuarioId == filtro.UsuarioId);
        if (filtro.EstadoAsistencia.HasValue) consulta = consulta.Where(r => r.EstadoAsistencia == filtro.EstadoAsistencia);
        if (filtro.Estado == EstadoReservaWeb.Pagada) consulta = consulta.Where(r => r.PagoConfirmadoEnUtc != null);
        if (filtro.Estado == EstadoReservaWeb.PendientePago) consulta = consulta.Where(r => r.PagoConfirmadoEnUtc == null &&
            (r.LiberadoEnUtc == null && r.VencePagoEnUtc > ahora || r.Pagos.Any(p => p.Estado == EstadoPago.Pendiente || p.ConciliacionEnCurso)));
        if (filtro.Estado == EstadoReservaWeb.Vencida) consulta = consulta.Where(r => r.PagoConfirmadoEnUtc == null &&
            (r.LiberadoEnUtc != null || r.VencePagoEnUtc <= ahora) && !r.Pagos.Any(p => p.Estado == EstadoPago.Pendiente || p.ConciliacionEnCurso));
        var pago = filtro.Fecha == FechaReporteReservas.Pago;
        decimal? extras = null;
        if (pago)
        {
            consulta = consulta.Where(r => r.PagoConfirmadoEnUtc != null);
            var cobrados = consulta.SelectMany(r => r.Participantes).SelectMany(p => p.Extras).Where(e => e.EnClub);
            if (filtro.DesdeUtc.HasValue) cobrados = cobrados.Where(e => e.CreadoEnUtc >= filtro.DesdeUtc.Value.UtcDateTime);
            if (filtro.HastaUtc.HasValue) cobrados = cobrados.Where(e => e.CreadoEnUtc < filtro.HastaUtc.Value.UtcDateTime);
            extras = await cobrados.SumAsync(e => e.Precio * e.Cantidad, ct);
        }
        if (filtro.DesdeUtc.HasValue) consulta = consulta.Where(r => (pago ? r.PagoConfirmadoEnUtc : r.InicioUtc) >= filtro.DesdeUtc.Value.UtcDateTime);
        if (filtro.HastaUtc.HasValue) consulta = consulta.Where(r => (pago ? r.PagoConfirmadoEnUtc : r.InicioUtc) < filtro.HastaUtc.Value.UtcDateTime);
        var resumen=await consulta.GroupBy(r=>1).Select(g=>new
        {
            Confirmado=g.Sum(r=>r.PagoConfirmadoEnUtc!=null?r.Total + (pago ? 0m : r.Participantes.SelectMany(p => p.Extras).Where(e => e.EnClub).Sum(e => e.Precio * e.Cantidad)):0m),
            Pendientes=g.LongCount(r=>r.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente),
            Utilizadas=g.LongCount(r=>r.EstadoAsistencia==EstadoAsistenciaReserva.Utilizada),
            NoAsistio=g.LongCount(r=>r.EstadoAsistencia==EstadoAsistenciaReserva.NoAsistio)
        }).SingleOrDefaultAsync(ct);
        var filas = consulta.OrderByDescending(r => pago ? r.PagoConfirmadoEnUtc : r.InicioUtc).ThenBy(r => r.Id)
            .Select(r => new ReservaReporte(r.Id, r.UsuarioId, r.Usuario.Nombre, r.Usuario.Telefono,
            r.NombrePaquete, r.Fecha, r.Hora, r.ZonaHoraria, r.InicioUtc,
            r.PagoConfirmadoEnUtc != null ? EstadoReservaWeb.Pagada :
                r.LiberadoEnUtc == null && r.VencePagoEnUtc > ahora || r.Pagos.Any(p => p.Estado == EstadoPago.Pendiente || p.ConciliacionEnCurso)
                    ? EstadoReservaWeb.PendientePago : EstadoReservaWeb.Vencida,
            r.Participantes.Count, r.Total + (pago ? 0m : r.Participantes.SelectMany(p => p.Extras).Where(e => e.EnClub).Sum(e => e.Precio * e.Cantidad)), r.PagoConfirmadoEnUtc,r.EstadoAsistencia,r.AsistenciaRegistradaEnUtc,r.AsistenciaRegistradaPorId,r.LlegadaConQr,r.LiberadoEnUtc));
        var pagina=await CrearAsync(filas,filtro,exportar,resumen?.Confirmado??0m,ct);
        return new(pagina.Datos,resumen?.Confirmado??0m,new(resumen?.Pendientes??0,resumen?.Utilizadas??0,resumen?.NoAsistio??0)) { ImporteExtrasClub = extras };
    }

    public Task<Reporte<PedidoReporte>> PedidosAsync(FiltroPedidos filtro, bool exportar, CancellationToken ct)
    {
        Validar(filtro);
        var consulta = db.Pedidos.AsNoTracking();
        if (filtro.UsuarioId.HasValue) consulta = consulta.Where(p => p.UsuarioId == filtro.UsuarioId);
        if (filtro.Estado.HasValue) consulta = consulta.Where(p => p.Estado == filtro.Estado);
        if (filtro.DesdeUtc.HasValue) consulta = consulta.Where(p => p.CreadoEnUtc >= filtro.DesdeUtc.Value.UtcDateTime);
        if (filtro.HastaUtc.HasValue) consulta = consulta.Where(p => p.CreadoEnUtc < filtro.HastaUtc.Value.UtcDateTime);
        var busqueda = filtro.Busqueda?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(busqueda)) consulta = consulta.Where(p => p.Detalles.Any(d =>
            d.Producto.Sku.ToUpper().Contains(busqueda) || d.Producto.Nombre.ToUpper().Contains(busqueda) ||
            d.OpcionSku!=null && d.OpcionSku.ToUpper().Contains(busqueda)));
        return CrearAsync(consulta.OrderByDescending(p => p.CreadoEnUtc).ThenBy(p => p.Id)
            .Select(p => new PedidoReporte(p.Id, p.UsuarioId, p.CreadoEnUtc, p.Estado,
                p.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario),
                db.PerfilesUsuario.Where(u => u.Id == p.UsuarioId).Select(u => u.Nombre).FirstOrDefault(),
                db.PerfilesUsuario.Where(u => u.Id == p.UsuarioId).Select(u => u.Telefono).FirstOrDefault(),
                p.Detalles.OrderBy(d => d.Id).Select(d => d.Producto.Nombre +
                    (d.OpcionId!=null ? " · " + d.OpcionValor : d.Talla == TallaPlayera.S ? " · S" : d.Talla == TallaPlayera.M ? " · M" :
                        d.Talla == TallaPlayera.L ? " · L" : d.Talla == TallaPlayera.XL ? " · XL" : "")).ToArray())), filtro, exportar, null, ct);
    }

    public async Task<Reporte<PagoAdministrativo>> PagosAsync(FiltroReportePagos filtro, bool exportar, CancellationToken ct)
    {
        Validar(filtro);
        var consulta = db.Pagos.AsNoTracking();
        if (filtro.UsuarioId.HasValue) consulta = consulta.Where(p => p.Pedido.UsuarioId == filtro.UsuarioId);
        if (filtro.PedidoId.HasValue) consulta = consulta.Where(p => p.PedidoId == filtro.PedidoId);
        if (filtro.Estado.HasValue) consulta = consulta.Where(p => p.Estado == filtro.Estado);
        if (filtro.DesdeUtc.HasValue) consulta = consulta.Where(p => p.ConfirmadoEnUtc >= filtro.DesdeUtc.Value.UtcDateTime);
        if (filtro.HastaUtc.HasValue) consulta = consulta.Where(p => p.ConfirmadoEnUtc < filtro.HastaUtc.Value.UtcDateTime);
        var referencia = filtro.Referencia?.Trim();
        if (!string.IsNullOrEmpty(referencia)) consulta = consulta.Where(p => p.ReferenciaExterna != null && p.ReferenciaExterna.Contains(referencia));
        var confirmado = await consulta.Where(p => p.Estado == EstadoPago.Confirmado).SumAsync(p => (decimal?)p.Importe, ct) ?? 0m;
        return await CrearAsync(consulta.OrderByDescending(p => p.ConfirmadoEnUtc ?? p.Pedido.CreadoEnUtc).ThenBy(p => p.Id)
            .Select(p => new PagoAdministrativo(p.Id, p.PedidoId, p.Pedido.UsuarioId, p.Importe,
                p.ReferenciaExterna, p.Estado, p.ConfirmadoEnUtc,
                db.PerfilesUsuario.Where(u => u.Id == p.Pedido.UsuarioId).Select(u => u.Nombre).FirstOrDefault())), filtro, exportar, confirmado, ct);
    }

    public async Task<Reporte<MembresiaReporte>> MembresiasAsync(FiltroReporteMembresias filtro, bool exportar, CancellationToken ct)
    {
        Validar(filtro);
        var consulta = db.Membresias.AsNoTracking();
        if (filtro.UsuarioId.HasValue) consulta = consulta.Where(m => m.UsuarioId == filtro.UsuarioId);
        if (filtro.Desde.HasValue) consulta = consulta.Where(m => m.InicioVigencia >= filtro.Desde);
        if (filtro.Hasta.HasValue) consulta = consulta.Where(m => m.InicioVigencia < filtro.Hasta);
        if (filtro.VigenteEn.HasValue) consulta = consulta.Where(m => m.InicioVigencia <= filtro.VigenteEn && m.FinVigenciaExclusivo > filtro.VigenteEn);
        var confirmado = await consulta.Where(m => m.Pago.Estado == EstadoPago.Confirmado).SumAsync(m => (decimal?)m.Pago.Importe, ct) ?? 0m;
        return await CrearAsync(consulta.OrderByDescending(m => m.InicioVigencia).ThenBy(m => m.Id)
            .Select(m => new MembresiaReporte(m.Id, m.UsuarioId, m.PagoId, m.InicioVigencia,
                m.FinVigenciaExclusivo, m.Pago.Estado, m.Pago.Importe,
                db.PerfilesUsuario.Where(u => u.Id == m.UsuarioId).Select(u => u.Nombre).FirstOrDefault())), filtro, exportar, confirmado, ct);
    }

    public Task<Reporte<ExistenciaProducto>> InventarioAsync(FiltroInventario filtro, bool exportar, CancellationToken ct)
    {
        Validar(filtro);
        return CrearAsync(ConsultasInventario.Crear(db, filtro), filtro, exportar, null, ct);
    }

    public async Task<ReporteCartaq> CartaqAsync(FiltroHistorialCartaq filtro, bool exportar, CancellationToken ct)
    {
        await using var lectura = await HistorialCartaqService.AbrirLecturaAsync(db, ct);
        var filas = HistorialCartaqService.Consulta(db, null, filtro);
        var confirmados = await filas.Where(f => f.Origen == OrigenCartaq.ContratacionV1 &&
                f.EstadoPago == EstadoPago.Confirmado && f.PagoConfirmadoEnUtc != null)
            .GroupBy(f => f.Entorno)
            .Select(g => new { Entorno = g.Key, Importe = g.Sum(f => f.ImportePago) }).ToListAsync(ct);
        var reporte = await CrearAsync(filas, filtro, exportar, null, ct);
        return new(reporte.Datos,
            confirmados.SingleOrDefault(x => x.Entorno == EntornoClip.Production)?.Importe ?? 0m,
            confirmados.SingleOrDefault(x => x.Entorno == EntornoClip.Sandbox)?.Importe ?? 0m);
    }

    private static async Task<Reporte<T>> CrearAsync<T>(IQueryable<T> consulta, FiltroPagina filtro,
        bool exportar, decimal? confirmado, CancellationToken ct)
    {
        if (!exportar) return new(await PaginacionConsulta.CrearAsync(consulta, filtro, ct), confirmado);
        // El límite se comprueba con una fila adicional y nunca se entrega un CSV truncado.
        var filas = await consulta.Take(10001).ToListAsync(ct);
        if (filas.Count > 10000) throw new ValidationException("La exportación supera 10000 filas. Acota los filtros y vuelve a intentarlo.");
        return new(new PaginaConsulta<T>(filas, filas.Count, 1, filas.Count), confirmado);
    }

    private static void Validar(object filtro) => Validator.ValidateObject(filtro, new ValidationContext(filtro), true);
}
