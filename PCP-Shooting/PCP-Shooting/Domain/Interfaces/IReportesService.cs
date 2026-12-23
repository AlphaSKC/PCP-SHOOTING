using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Domain.Interfaces;

public interface IReportesService
{
    Task<Reporte<EventoReporte>> EventosAsync(FiltroReporteEventos filtro,bool exportar,CancellationToken ct);
    Task<ReporteCartaq> CartaqAsync(FiltroHistorialCartaq filtro, bool exportar, CancellationToken ct);
    Task<ReporteOrdenesAlimentos> OrdenesAlimentosAsync(FiltroReporteOrdenesAlimentos filtro,bool exportar,CancellationToken ct);
    Task<Reporte<AlimentoReporte>> AlimentosAsync(FiltroReporteAlimentos filtro, bool exportar, CancellationToken ct);
    Task<ReporteIngresos> IngresosAsync(FiltroFechas filtro, CancellationToken ct);
    Task<ReporteReservas> ReservasAsync(FiltroReporteReservas filtro, bool exportar, CancellationToken ct);
    Task<Reporte<PedidoReporte>> PedidosAsync(FiltroPedidos filtro, bool exportar, CancellationToken ct);
    Task<Reporte<PagoAdministrativo>> PagosAsync(FiltroReportePagos filtro, bool exportar, CancellationToken ct);
    Task<Reporte<MembresiaReporte>> MembresiasAsync(FiltroReporteMembresias filtro, bool exportar, CancellationToken ct);
    Task<Reporte<ExistenciaProducto>> InventarioAsync(FiltroInventario filtro, bool exportar, CancellationToken ct);
}
