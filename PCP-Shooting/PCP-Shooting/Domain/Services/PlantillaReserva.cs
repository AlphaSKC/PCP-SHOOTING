using System.Globalization;
using System.Net;
using System.Text.Json;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class PlantillaReserva
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-MX");

    private static readonly string Diseno = CargarDiseno();

    private static string CargarDiseno()
    {
        using var recurso = typeof(PlantillaReserva).Assembly.GetManifestResourceStream("PCP.ReservaPagada.html")
            ?? throw new InvalidOperationException("Falta el diseño E04.");
        using var lector = new StreamReader(recurso);
        var html = lector.ReadToEnd();
        return html[html.IndexOf("<!DOCTYPE", StringComparison.OrdinalIgnoreCase)..];
    }

    internal static string Crear(ReservaWeb reserva, string sitio, string de, string para, bool prueba)
    {
        var folio = reserva.Id.ToString("N")[..8].ToUpperInvariant();
        var origen = new Uri(sitio);
        var enlace = new Uri(origen, $"/reservar/confirmacion/{reserva.Id:D}").AbsoluteUri;
        var logo = new Uri(origen, "/logo-pcp-blanco.png").AbsoluteUri;
        var fecha = reserva.Fecha.ToString("dd 'de' MMMM 'de' yyyy", Cultura);
        var hora = reserva.Hora.ToString("HH:mm", Cultura);
        var cantidad = reserva.Participantes.Count;
        var aviso = prueba ? "[PRUEBA] Clip Sandbox · Sin cobro real" : "Pago confirmado";
        var asunto = $"{(prueba ? "[PRUEBA] " : "")}PCP Shooting · Reserva {folio} pagada";
        var texto = $"""
            {aviso}
            Reserva {folio} · {reserva.NombrePaquete}
            Fecha: {fecha}
            Hora: {hora} (hora local del club)
            Participantes: {cantidad}

            Consulta el detalle con la cuenta titular de la reserva en {enlace}
            """;
        // Una pasada evita reinterpretar marcadores en el nombre del paquete.
        var html = System.Text.RegularExpressions.Regex.Replace(Diseno, @"\[\[(\w+)\]\]", m => WebUtility.HtmlEncode(m.Groups[1].Value switch
        {
            "logo" => logo,
            "aviso" => aviso,
            "folio" => folio,
            "paquete" => reserva.NombrePaquete,
            "fecha" => fecha,
            "hora" => hora,
            "participantes" => cantidad.ToString(Cultura),
            "enlace" => enlace,
            _ => throw new InvalidOperationException("Marcador desconocido en E04.")
        }));
        return JsonSerializer.Serialize(new { from = de, to = new[] { para }, subject = asunto, text = texto, html });
    }
}
