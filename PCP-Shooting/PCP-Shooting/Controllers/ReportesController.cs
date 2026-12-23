using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;

namespace PCP_Shooting.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize(Policy = "Administrador")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportesController(IReportesService reportes) : ControllerBase
{
    [HttpGet("ingresos")]
    public Task<ReporteIngresos> Ingresos([FromQuery] FiltroFechas filtro, CancellationToken ct) =>
        reportes.IngresosAsync(filtro, ct);

    [HttpGet("cartaq")]
    public async Task<IActionResult> Cartaq([FromQuery] FiltroHistorialCartaq filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.CartaqAsync(filtro, formato == "csv", ct);
        if (formato == "json") return Ok(reporte);
        return Responder(new Reporte<FilaHistorialCartaq>(reporte.Datos, null), formato, "cartaq",
            ["Id", "Origen", "UsuarioId", "BeneficiarioId", "NombreBeneficiario", "NumeroCliente", "Entorno",
                "FechaReferenciaUtc", "InicioVigencia", "FinVigenciaExclusivo", "TipoContratacion", "EstadoContratacion",
                "TotalContratado", "PagoId", "PedidoId", "EstadoPago", "ImportePago", "PagoConfirmadoEnUtc", "MembresiaAnteriorId", "RegularizacionId",
                "RegularizadaEnProduction", "RegularizadaEnSandbox"],
            r => [r.Id, r.Origen, r.UsuarioId, r.BeneficiarioId, r.NombreBeneficiario, r.NumeroCliente, r.Entorno,
                r.FechaReferenciaUtc, r.InicioVigencia, r.FinVigenciaExclusivo, r.TipoContratacion, r.EstadoContratacion,
                r.TotalContratado, r.PagoId, r.PedidoId, r.EstadoPago, r.ImportePago, r.PagoConfirmadoEnUtc, r.MembresiaAnteriorId, r.RegularizacionId,
                r.RegularizadaEnProduction, r.RegularizadaEnSandbox]);
    }

    [HttpGet("eventos")]
    public async Task<IActionResult> Eventos([FromQuery] FiltroReporteEventos filtro,CancellationToken ct,
        [FromQuery,RegularExpression("^(json|csv)$")] string formato="json")
    {
        var reporte=await reportes.EventosAsync(filtro,formato=="csv",ct);
        return Responder(reporte,formato,"eventos",["Id","Titulo","Slug","InicioUtc","FinUtc","Estado","Cupo"],
            e=>[e.Id,e.Titulo,e.Slug,e.InicioUtc,e.FinUtc,e.Estado,e.Cupo]);
    }

    [HttpGet("ordenes-alimentos")]
    public async Task<IActionResult> OrdenesAlimentos([FromQuery] FiltroReporteOrdenesAlimentos filtro,CancellationToken ct,
        [FromQuery,RegularExpression("^(json|csv)$")] string formato="json")
    {
        var reporte=await reportes.OrdenesAlimentosAsync(filtro,formato=="csv",ct);
        if(formato!="csv") return Ok(reporte);
        return Responder(new Reporte<OrdenAlimentosReporte>(reporte.Datos,reporte.ImporteConfirmado),formato,"ordenes-alimentos",
            ["Id","OrdenId","FolioOrden","ClienteId","NombreRecogida","EsMostrador","ProductoId","Sku","NombreProducto","CreadaEnUtc","Estado","Pagada","MetodoCobro","PagoConfirmadoEnUtc","EntregadaEnUtc","Cantidad","PrecioUnitario","TotalPartida","NoRecogidoEnUtc","CantidadMerma","CantidadReintegrada","CerradaPorFaltanteEnUtc","CantidadSinExistencia"],
            a=>[a.Id,a.OrdenId,a.FolioOrden,a.ClienteId,a.NombreRecogida,a.EsMostrador,a.ProductoId,a.Sku,a.NombreProducto,a.CreadaEnUtc,a.Estado,a.Pagada,a.MetodoCobro,a.PagoConfirmadoEnUtc,a.EntregadaEnUtc,a.Cantidad,a.PrecioUnitario,a.Total,a.NoRecogidoEnUtc,a.CantidadMerma,a.CantidadReintegrada,a.CerradaPorFaltanteEnUtc,a.CantidadSinExistencia]);
    }

    [HttpGet("alimentos")]
    public async Task<IActionResult> Alimentos([FromQuery] FiltroReporteAlimentos filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.AlimentosAsync(filtro, formato == "csv", ct);
        return Responder(reporte, formato, "alimentos",
            ["Id", "PedidoId", "FolioPedido", "UsuarioId", "NombreCliente", "ProductoId", "Sku", "NombreProducto", "CreadoEnUtc", "EstadoPedido", "Cantidad", "PrecioUnitario", "TotalAlimentos"],
            a => [a.Id, a.PedidoId, a.FolioPedido, a.UsuarioId, a.NombreCliente, a.ProductoId, a.Sku,
                a.NombreProducto, a.CreadoEnUtc, a.Estado, a.Cantidad, a.PrecioUnitario, a.Total]);
    }

    [HttpGet("reservas")]
    public async Task<IActionResult> Reservas([FromQuery] FiltroReporteReservas filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.ReservasAsync(filtro, formato == "csv", ct);
        if(formato!="csv")return Ok(reporte);
        return Responder(new Reporte<ReservaReporte>(reporte.Datos,reporte.ImporteConfirmado), formato, "reservas",
            ["Id", "Folio", "UsuarioId", "NombreCliente", "TelefonoCliente", "NombrePaquete", "Fecha", "Hora", "ZonaHoraria", "InicioUtc", "Estado", "CantidadParticipantes", "TotalReserva", "PagoConfirmadoEnUtc","EstadoAsistencia","AsistenciaRegistradaEnUtc","AsistenciaRegistradaPorId","LlegadaConQr","LiberadoEnUtc"],
            r => [r.Id, r.Folio, r.UsuarioId, r.NombreCliente, r.TelefonoCliente, r.NombrePaquete, r.Fecha, r.Hora,
                r.ZonaHoraria, r.InicioUtc, r.Estado, r.CantidadParticipantes, r.Total, r.PagoConfirmadoEnUtc,r.EstadoAsistencia,r.AsistenciaRegistradaEnUtc,r.AsistenciaRegistradaPorId,r.LlegadaConQr,r.LiberadoEnUtc]);
    }

    [HttpGet("pedidos")]
    public async Task<IActionResult> Pedidos([FromQuery] FiltroPedidos filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.PedidosAsync(filtro, formato == "csv", ct);
        return Responder(reporte, formato, "pedidos", ["Id", "UsuarioId", "CreadoEnUtc", "Estado", "TotalPedido", "NombreCliente", "Folio", "Productos"],
            p => [p.Id, p.UsuarioId, p.CreadoEnUtc, p.Estado, p.Total, p.NombreCliente, p.Folio, string.Join("; ", p.Productos)]);
    }

    [HttpGet("pagos")]
    public async Task<IActionResult> Pagos([FromQuery] FiltroReportePagos filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.PagosAsync(filtro, formato == "csv", ct);
        return Responder(reporte, formato, "pagos", ["Id", "PedidoId", "UsuarioId", "Importe", "ReferenciaExterna", "Estado", "ConfirmadoEnUtc", "NombreCliente", "FolioPedido"],
            p => [p.Id, p.PedidoId, p.UsuarioId, p.Importe, p.ReferenciaExterna, p.Estado, p.ConfirmadoEnUtc, p.NombreCliente, p.PedidoId.ToString("N")[..8].ToUpperInvariant()]);
    }

    [HttpGet("membresias")]
    public async Task<IActionResult> Membresias([FromQuery] FiltroReporteMembresias filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.MembresiasAsync(filtro, formato == "csv", ct);
        return Responder(reporte, formato, "membresias", ["Id", "UsuarioId", "PagoId", "InicioVigencia", "FinVigenciaExclusivo", "EstadoPago", "ImportePago", "NombreCliente"],
            m => [m.Id, m.UsuarioId, m.PagoId, m.InicioVigencia, m.FinVigenciaExclusivo, m.EstadoPago, m.Importe, m.NombreCliente]);
    }

    [HttpGet("inventario")]
    public async Task<IActionResult> Inventario([FromQuery] FiltroInventario filtro, CancellationToken ct,
        [FromQuery, RegularExpression("^(json|csv)$")] string formato = "json")
    {
        var reporte = await reportes.InventarioAsync(filtro, formato == "csv", ct);
        return Responder(reporte, formato, "inventario", ["ProductoId", "Sku", "Nombre", "Categoria", "Activo", "EsVendible", "Existencia", "StockMinimo", "BajoMinimo", "Apartada", "Disponible"],
            p => [p.ProductoId, p.Sku, p.Nombre, p.Categoria, p.Activo, p.EsVendible, p.Existencia, p.StockMinimo, p.BajoMinimo,p.Apartada,p.Disponible]);
    }

    private IActionResult Responder<T>(Reporte<T> reporte, string formato, string nombre,
        string[] encabezados, Func<T, object?[]> columnas) => formato == "csv"
        ? File(CsvReporte.Crear(encabezados, reporte.Datos.Elementos, columnas), "text/csv; charset=utf-8", $"reporte-{nombre}.csv")
        : Ok(reporte);
}
