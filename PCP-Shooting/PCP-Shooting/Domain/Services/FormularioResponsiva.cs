using System.Net;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class FormularioResponsiva
{
    private static readonly CampoResponsiva Lugar = new("lugar", "Lugar de la actividad", true, 120);
    private static readonly CampoResponsiva[] Menores =
    [
        new("alergiasMedicamentos", "Alergias, padecimientos o medicamentos (indica Ninguna si corresponde)", true, 1000),
        new("parentesco", "Parentesco del tutor", true, 80),
        new("telefono", "Teléfono del tutor", true, 30),
        new("identificacionTipo", "Tipo de identificación del tutor", true, 80),
        new("identificacionFolio", "Folio de identificación del tutor", true, 100),
        new("contactoEmergencia.nombre", "Nombre del contacto de emergencia", true, 150),
        new("contactoEmergencia.telefono", "Teléfono de emergencia", true, 30),
        new("contactoEmergencia.parentesco", "Parentesco del contacto de emergencia", true, 80)
    ];

    internal static CampoResponsiva[] Campos(DocumentoResponsivaConsulta? d)
    {
        if (d is null || d.AplicaA == "General") return [];
        CampoResponsiva[] campos = d.AplicaA == "Menores" ? Menores : [];
        return d.Lugar == null ? [Lugar, .. campos] : campos;
    }

    private static string? Valor(DatosResponsiva datos, string clave) => clave switch
    {
        "lugar" => datos.Lugar,
        "alergiasMedicamentos" => datos.AlergiasMedicamentos,
        "parentesco" => datos.Parentesco,
        "telefono" => datos.Telefono,
        "identificacionTipo" => datos.IdentificacionTipo,
        "identificacionFolio" => datos.IdentificacionFolio,
        "contactoEmergencia.nombre" => datos.ContactoEmergencia?.Nombre,
        "contactoEmergencia.telefono" => datos.ContactoEmergencia?.Telefono,
        "contactoEmergencia.parentesco" => datos.ContactoEmergencia?.Parentesco,
        _ => throw new InvalidOperationException()
    };

    internal static DatosResponsiva? Validar(DocumentoResponsiva d, DatosResponsiva? entrada)
    {
        if (d.AplicaA == "General")
        {
            if (entrada != null) throw new OperacionException(400, "Esta versión no solicita datos adicionales.");
            return null;
        }
        if (d.Lugar != null && entrada?.Lugar != null && entrada.Lugar.Trim() != d.Lugar)
            throw new OperacionException(400, "El lugar no coincide con la versión del documento.");
        var datos = entrada ?? new();
        datos = datos with { Lugar = d.Lugar ?? datos.Lugar?.Trim() };
        if (d.AplicaA == "Adultos" && datos != new DatosResponsiva(datos.Lugar))
            throw new OperacionException(400, "La carta de adultos solo admite el lugar.");
        foreach (var campo in d.AplicaA == "Menores" ? new[] { Lugar }.Concat(Menores) : new[] { Lugar })
        {
            var valor = Valor(datos, campo.Clave);
            if (string.IsNullOrWhiteSpace(valor) || valor.Length > campo.MaxLength || valor.Contains('\0'))
                throw new OperacionException(400, $"Campo obligatorio o inválido: {campo.Clave}.");
        }
        return datos;
    }

    internal static string Html(DatosResponsiva? datos)
    {
        if (datos == null) return "";
        return string.Concat(new[] { Lugar }.Concat(Menores).Where(c => Valor(datos, c.Clave) != null)
            .Select(c => $"<p>{c.Etiqueta}: {WebUtility.HtmlEncode(Valor(datos, c.Clave))}</p>"));
    }
}
