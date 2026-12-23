using System.ComponentModel.DataAnnotations;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Models;

public sealed class FiltroReporteEventos : FiltroFechas
{
    [EnumDataType(typeof(EstadoEvento))] public EstadoEvento? Estado { get; init; }
}
public sealed record EventoReporte(Guid Id,string Titulo,string Slug,DateTime InicioUtc,DateTime FinUtc,EstadoEvento Estado,int? Cupo=null);

public enum FechaReporteAlimentos { Creacion=0,Cobro=1,Entrega=2,NoRecogido=3,CierrePorFaltante=4 }
public sealed class FiltroReporteOrdenesAlimentos : FiltroFechas
{
    public Guid? UsuarioId { get; init; }
    public Guid? ProductoId { get; init; }
    public bool? EsMostrador { get; init; }
    public bool? Pagada { get; init; }
    [EnumDataType(typeof(EstadoOrdenAlimentos))] public EstadoOrdenAlimentos? Estado { get; init; }
    [EnumDataType(typeof(MetodoCobroAlimentos))] public MetodoCobroAlimentos? MetodoCobro { get; init; }
    [EnumDataType(typeof(FechaReporteAlimentos))] public FechaReporteAlimentos Fecha { get; init; }
}
public sealed record OrdenAlimentosReporte(Guid Id,Guid OrdenId,Guid? ClienteId,string NombreRecogida,bool EsMostrador,
    Guid ProductoId,string Sku,string NombreProducto,DateTime CreadaEnUtc,EstadoOrdenAlimentos Estado,
    bool Pagada,MetodoCobroAlimentos? MetodoCobro,DateTime? PagoConfirmadoEnUtc,DateTime? EntregadaEnUtc,
    int Cantidad,decimal PrecioUnitario,decimal Total,DateTime? NoRecogidoEnUtc=null,int CantidadMerma=0,int CantidadReintegrada=0,
    DateTime? CerradaPorFaltanteEnUtc=null,int CantidadSinExistencia=0)
{
    public string FolioOrden => "ALI-"+OrdenId.ToString("N")[..8].ToUpperInvariant();
}
public sealed record ReporteOrdenesAlimentos(PaginaConsulta<OrdenAlimentosReporte> Datos,decimal ImporteConfirmado,
    decimal ImporteEntregado,decimal ImportePendiente,long UnidadesMerma=0,long UnidadesReintegradas=0,decimal ValorMermaPrecioVenta=0);

public sealed class FiltroReporteAlimentos : FiltroFechas
{
    public Guid? UsuarioId { get; init; }
    public Guid? ProductoId { get; init; }
}

public sealed record AlimentoReporte(Guid Id, Guid PedidoId, Guid UsuarioId, string? NombreCliente,
    Guid ProductoId, string Sku, string NombreProducto, DateTime CreadoEnUtc, EstadoPedido Estado,
    int Cantidad, decimal PrecioUnitario, decimal Total)
{
    public string FolioPedido => PedidoId.ToString("N")[..8].ToUpperInvariant();
}

public enum FechaReporteReservas { Actividad, Pago }

public sealed class FiltroReporteReservas : FiltroFechas
{
    [EnumDataType(typeof(FechaReporteReservas))] public FechaReporteReservas Fecha { get; init; }
    public Guid? UsuarioId { get; init; }
    [EnumDataType(typeof(EstadoReservaWeb))] public EstadoReservaWeb? Estado { get; init; }
    [EnumDataType(typeof(EstadoAsistenciaReserva))] public EstadoAsistenciaReserva? EstadoAsistencia { get; init; }
}

public sealed record ResumenAsistenciaReservas(long Pendientes,long Utilizadas,long NoAsistio);
public sealed record ReporteReservas(PaginaConsulta<ReservaReporte> Datos,decimal ImporteConfirmado,ResumenAsistenciaReservas Asistencia)
{
    public decimal? ImporteExtrasClub { get; init; }
}

public sealed record IngresoFuente(string Fuente, decimal Produccion, decimal Sandbox, decimal SinClasificar);
public sealed record ReporteIngresos(IngresoFuente[] Fuentes)
{
    public decimal ImporteConfirmado => Fuentes.Sum(f => f.Produccion);
    public decimal ImporteSandbox => Fuentes.Sum(f => f.Sandbox);
    public decimal ImporteSinClasificar => Fuentes.Sum(f => f.SinClasificar);
}

public sealed record ReservaReporte(Guid Id, Guid UsuarioId, string NombreCliente, string? TelefonoCliente,
    string NombrePaquete, DateOnly Fecha, TimeOnly Hora, string ZonaHoraria, DateTime InicioUtc,
    EstadoReservaWeb Estado, int CantidadParticipantes, decimal Total, DateTime? PagoConfirmadoEnUtc,
    EstadoAsistenciaReserva EstadoAsistencia,DateTime? AsistenciaRegistradaEnUtc,Guid? AsistenciaRegistradaPorId,bool LlegadaConQr, DateTime? LiberadoEnUtc=null)
{
    public string Folio => Id.ToString("N")[..8].ToUpperInvariant();
}

public sealed class FiltroReportePagos : FiltroFechas
{
    public Guid? UsuarioId { get; init; }
    public Guid? PedidoId { get; init; }
    [EnumDataType(typeof(EstadoPago))] public EstadoPago? Estado { get; init; }
    [StringLength(200)] public string? Referencia { get; init; }
}

public sealed class FiltroReporteMembresias : FiltroPagina, IValidatableObject
{
    public Guid? UsuarioId { get; init; }
    public DateOnly? Desde { get; init; }
    public DateOnly? Hasta { get; init; }
    public DateOnly? VigenteEn { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Desde.HasValue && Hasta.HasValue && Hasta <= Desde)
            yield return new ValidationResult("Hasta debe ser posterior a Desde.", new[] { nameof(Hasta) });
    }
}

public sealed record MembresiaReporte(Guid Id, Guid UsuarioId, Guid PagoId,
    DateOnly InicioVigencia, DateOnly FinVigenciaExclusivo, EstadoPago EstadoPago, decimal Importe, string? NombreCliente = null);

public sealed record PedidoReporte(Guid Id, Guid UsuarioId, DateTime CreadoEnUtc, EstadoPedido Estado, decimal Total,
    string? NombreCliente, string? TelefonoCliente, IReadOnlyList<string> Productos)
{
    public string Folio => Id.ToString("N")[..8].ToUpperInvariant();
}

public sealed record Reporte<T>(PaginaConsulta<T> Datos, decimal? ImporteConfirmado = null);
