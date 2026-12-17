using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Models;

[JsonConverter(typeof(JsonStringEnumConverter<OrigenCartaq>))]
public enum OrigenCartaq { Historica, ContratacionV1 }

public sealed class FiltroHistorialCartaq : FiltroFechas
{
    public Guid? BeneficiarioId { get; init; }
    [EnumDataType(typeof(OrigenCartaq))] public OrigenCartaq? Origen { get; init; }
    [EnumDataType(typeof(EntornoClip))] public EntornoClip? Entorno { get; init; }
    [EnumDataType(typeof(EstadoPago))] public EstadoPago? EstadoPago { get; init; }
}

public sealed class FilaHistorialCartaq
{
    public Guid Id { get; init; }
    public OrigenCartaq Origen { get; init; }
    public Guid UsuarioId { get; init; }
    public Guid? BeneficiarioId { get; init; }
    public string? NombreBeneficiario { get; init; }
    public string? NumeroCliente { get; init; }
    public EntornoClip? Entorno { get; init; }
    public DateTime FechaReferenciaUtc { get; init; }
    public DateOnly? InicioVigencia { get; init; }
    public DateOnly? FinVigenciaExclusivo { get; init; }
    public TipoContratacionCartaq? TipoContratacion { get; init; }
    public EstadoContratacionCartaq? EstadoContratacion { get; init; }
    public decimal? TotalContratado { get; init; }
    public Guid? PagoId { get; init; }
    public Guid? PedidoId { get; init; }
    public EstadoPago? EstadoPago { get; init; }
    public decimal? ImportePago { get; init; }
    public DateTime? PagoConfirmadoEnUtc { get; init; }
    public Guid? MembresiaAnteriorId { get; init; }
    public Guid? RegularizacionId { get; init; }
    public bool RegularizadaEnProduction { get; init; }
    public bool RegularizadaEnSandbox { get; init; }
}

public sealed record ReporteCartaq(PaginaConsulta<FilaHistorialCartaq> Datos,
    decimal ImporteConfirmadoProduction, decimal ImporteConfirmadoSandbox);
