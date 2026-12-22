using System.Globalization;
using System.Net;
using System.Text.Json;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class PlantillaReserva
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-MX");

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
        var html = $"""
            <!doctype html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
            <body style="margin:0;background:#f2f2f2;color:#141414;font-family:Arial,sans-serif">
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0"><tr><td align="center" style="padding:20px 10px">
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#fff">
            <tr><td bgcolor="#000000" style="padding:20px 24px;color:#fff">
            <img width="134" src="{WebUtility.HtmlEncode(logo)}" alt="PCP Shooting" style="display:block;color:#fff"></td></tr>
            <tr><td style="padding:26px 24px">
            <strong style="font-size:14px;color:{(prueba ? "#a23c00" : "#14633c")}">{aviso}</strong>
            <h1 style="font-size:26px;margin:10px 0 6px">Tu reserva está confirmada</h1>
            <p style="margin:0 0 22px;color:#424242">Folio <strong>{folio}</strong></p>
            <div style="padding:18px;background:#f7f7f7;line-height:1.6;overflow-wrap:anywhere">
            <strong>{WebUtility.HtmlEncode(reserva.NombrePaquete)}</strong><br>
            {fecha}<br>{hora} · Hora local del club<br>Participantes: {cantidad}</div>
            <p style="line-height:1.5">Inicia sesión con la cuenta titular para consultar los detalles.</p>
            <a href="{WebUtility.HtmlEncode(enlace)}" style="display:inline-block;background:#000;color:#fff;text-decoration:none;padding:14px 22px;font-weight:bold;border-radius:5px">Ver mi reservación</a>
            </td></tr></table></td></tr></table></body></html>
            """;
        return JsonSerializer.Serialize(new { from = de, to = new[] { para }, subject = asunto, text = texto, html });
    }
}
