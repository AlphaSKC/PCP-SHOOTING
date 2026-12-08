using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class ClipSandboxOptions
{
    public bool Enabled { get; set; }
    public bool CheckoutEnabled { get; set; }
    public bool ConciliacionEnabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
}

public sealed record ConsultaClipSandbox(Guid Id, decimal Importe, string Moneda, string Estado, string Codigo, bool Aprobado, string? AutenticacionUrl, string? ReferenciaExterna = null);

/// <summary>Herramienta administrativa de diagnóstico. Nunca aplica pagos a entidades de negocio.</summary>
public sealed class ClipSandboxService(IHttpClientFactory clients, IOptions<ClipSandboxOptions> options)
{
    public async Task<ConsultaClipSandbox> ConsultarAsync(Guid id, CancellationToken ct)
    {
        var config = options.Value;
        if (!config.Enabled) throw new OperacionException(404, "Clip Sandbox no está habilitado.");
        if (!config.ApiKey.StartsWith("test_", StringComparison.Ordinal) || config.ApiKey.Any(char.IsWhiteSpace)
            || config.ApiKey.Contains(':') || string.IsNullOrWhiteSpace(config.SecretKey) || config.SecretKey.Any(char.IsWhiteSpace))
            throw new OperacionException(503, "Configura las credenciales de pruebas de Clip en el backend.");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.payclip.com/payments/{id:D}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(config.ApiKey + ":" + config.SecretKey)));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        try
        {
            using var response = await clients.CreateClient("ClipSandbox").SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) throw new OperacionException(404, "No se encontró el pago de pruebas en Clip.");
            if (!response.IsSuccessStatusCode) throw new OperacionException(502, "Clip no pudo consultar el pago de pruebas.");
            var raw = await response.Content.ReadAsStringAsync(ct);
            if (raw.Length > 65536) throw new OperacionException(502, "Respuesta de Clip inválida.");
            using var doc = JsonDocument.Parse(raw); var root = doc.RootElement;
            // La clave test_ es necesaria, y se comprueba además el comercio Sandbox de la respuesta.
            var merchant = root.GetProperty("affiliation").GetProperty("merchant_name").GetString();
            if (merchant is null || !merchant.EndsWith(" SANDBOX", StringComparison.OrdinalIgnoreCase)
                || root.GetProperty("id").GetGuid() != id || root.GetProperty("currency").GetString() != "MXN")
                throw new OperacionException(502, "La respuesta no corresponde al pago Sandbox solicitado.");
            var estado = root.GetProperty("status").GetString() ?? "";
            var codigo = root.GetProperty("status_detail").GetProperty("code").GetString() ?? "";
            if (estado is not ("approved" or "pending" or "authorized" or "rejected" or "cancelled" or "refunded")
                || codigo.Length > 32 || !codigo.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
                throw new OperacionException(502, "Estado de Clip no reconocido.");
            string? url = null;
            if (estado == "pending" && codigo == "PE-3DS01" && root.TryGetProperty("pending_action", out var action)
                && action.TryGetProperty("url", out var value) && Uri.TryCreate(value.GetString(), UriKind.Absolute, out var uri)
                && uri.Scheme == "https" && uri.Host == "3ds.payclip.com" && uri.IsDefaultPort && uri.UserInfo.Length == 0)
                url = uri.AbsoluteUri;
            return new(id, root.GetProperty("amount").GetDecimal(), "MXN", estado, codigo,
                estado == "approved" && codigo == "AP-PAI01", url,
                root.TryGetProperty("external_reference", out var reference) ? reference.GetString() : null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new OperacionException(504, "Clip tardó demasiado en responder."); }
        catch (HttpRequestException) { throw new OperacionException(502, "No se pudo conectar con Clip."); }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        { throw new OperacionException(502, "Respuesta de Clip inválida."); }
    }
}
