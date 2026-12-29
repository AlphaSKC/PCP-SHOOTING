using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class UnidadesReserva
{
    public static decimal ImporteCotizado(ReservaWeb reserva) => Importe(
        reserva.Participantes.Sum(p => Importe(p.PrecioUnitarioCartaq ?? reserva.PrecioPorPersona, p.CantidadPaquetes) + p.Extras.Where(e => !e.EnClub).Sum(e => e.Precio * e.Cantidad)), 1);

    public static void ValidarCotizacion(ReservaWeb reserva, Guid? version, decimal? importe)
    {
        var requiereConfirmacion = reserva.Participantes.Any(p => p.CantidadPaquetes != 1 || p.Extras.Any() || p.ClientePersonaId.HasValue);
        if (requiereConfirmacion && (!version.HasValue || !importe.HasValue)
            || version.HasValue && version.Value != reserva.VersionBeneficiarios
            || importe.HasValue && importe.Value != reserva.Total)
            throw new OperacionException(409, "La selección o el importe cambió. Recarga la reserva y confirma el total antes de pagar.");
    }
    public static int Contar(IEnumerable<int> cantidades)
    {
        var valores = cantidades.ToArray(); var total = valores.Sum(n => (long)n);
        if (valores.Length == 0 || valores.Any(n => n < 1) || total > int.MaxValue)
            throw new ValidationException("La cantidad de paquetes excede los límites permitidos.");
        return (int)total;
    }
    public static decimal Importe(decimal precio, int unidades)
    {
        var total = precio * unidades;
        if (total <= 0 || total > 9999999999.99m) throw new ValidationException("El importe total excede el límite permitido.");
        return total;
    }
    public static int Consumo(int porPaquete, int unidades)
    {
        var total = (long)porPaquete * unidades;
        if (total < 1 || total > 1500000) throw new ValidationException("Los consumibles totales exceden el límite permitido.");
        return (int)total;
    }
    public static string HashCreacion(string original, IReadOnlyList<ParticipanteReservaDatos> participantes)
    {
        if (participantes.Any(p => p.NumeroCliente != null || p.ClientePersonaId.HasValue))
            original += "|personas:" + JsonSerializer.Serialize(participantes.OrderBy(p => p.LineaId)
                .Select(p => new { p.LineaId, p.NumeroCliente, p.ClientePersonaId }));
        // Mantener exactamente el hash anterior para solicitudes con una unidad por participante.
        if (participantes.Any(p => p.CantidadPaquetes != 1))
            original += "|unidades:" + JsonSerializer.Serialize(participantes.OrderBy(p => p.LineaId).Select(p => new { p.LineaId, p.CantidadPaquetes }));
        if (participantes.Any(p => p.Extras == null || p.Extras.Any(e => e == null)))
            throw new ValidationException("Indica una lista válida de extras.");
        if (participantes.Any(p => p.Extras.Length > 0))
            original += "|extras:" + JsonSerializer.Serialize(participantes.OrderBy(p => p.LineaId)
                .Select(p => new { p.LineaId, Extras = p.Extras.OrderBy(e => e.ExtraId) }));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(original)));
    }
}
