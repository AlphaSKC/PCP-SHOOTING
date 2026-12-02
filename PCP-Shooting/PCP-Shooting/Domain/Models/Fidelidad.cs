using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Models;

public sealed class GuardarConfiguracionFidelidad
{
    [JsonRequired] public bool Activa { get; init; }
    [Range(2,30)] public int VisitasRequeridas { get; init; }
    [StringLength(200)] public string? Recompensa { get; init; }
    [Range(1,9007199254740991L)] public long Version { get; init; }
}
public sealed class AjustarFidelidad
{
    public Guid IdOperacion { get; init; }
    [Range(-30,30)] public int Cambio { get; init; }
    [Required,StringLength(200,MinimumLength=3)] public string Motivo { get; init; }="";
}
public sealed record CanjearFidelidad(Guid IdOperacion);
public sealed record ConfiguracionFidelidadConsulta(bool Activa,int VisitasRequeridas,string Recompensa,long Version,DateTime ActualizadoEnUtc);
public sealed record MovimientoFidelidadConsulta(Guid Id,TipoMovimientoFidelidad Tipo,DateTime FechaUtc,Guid? ReservaId,string? FolioReserva,int Cambio,string Motivo,Guid? ActorId);
public sealed record RecompensaEntregadaConsulta(Guid Id,string Descripcion,int VisitasRequeridas,Guid ReservaId,DateTime EntregadaEnUtc);
public sealed record TarjetaFidelidadConsulta(bool Activa,int VisitasRequeridas,string Recompensa,int Sellos,int RecompensasPendientes,
    long TotalVisitas,IReadOnlyList<MovimientoFidelidadConsulta> Historial,bool LlegadasIntegradas=false,int RecompensasCanjeables=0,bool SelloAgregado=false,RecompensaEntregadaConsulta? RecompensaEntregada=null);
