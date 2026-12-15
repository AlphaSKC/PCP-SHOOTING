using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class ClipSandboxOptions
{
    public EntornoClip Environment { get; set; } = EntornoClip.Sandbox;
    public string MerchantName { get; set; } = "";
    public bool Enabled { get; set; }
    public bool CheckoutEnabled { get; set; }
    public bool ConciliacionEnabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public bool WebhookEnabled { get; set; }
    public string WebhookUrl { get; set; } = "";

    public void ValidarCredenciales()
    {
        if (WebhookEnabled && (WebhookUrl.Length > 2048 || WebhookUrl.Any(char.IsWhiteSpace) || !Uri.TryCreate(WebhookUrl, UriKind.Absolute, out var webhook) || webhook.Scheme != "https"
            || !string.IsNullOrEmpty(webhook.UserInfo) || !string.IsNullOrEmpty(webhook.Query) || !string.IsNullOrEmpty(webhook.Fragment)))
            throw new OperacionException(503, "Configura WebhookUrl de Clip como URL HTTPS del endpoint, sin credenciales, query ni fragmento.");
        var sandbox = Environment == EntornoClip.Sandbox;
        if (!Enum.IsDefined(Environment) || string.IsNullOrWhiteSpace(ApiKey) || ApiKey.Any(char.IsWhiteSpace) || ApiKey.Contains(':')
            || ApiKey.StartsWith("Bearer", StringComparison.OrdinalIgnoreCase) || ApiKey.StartsWith("Basic", StringComparison.OrdinalIgnoreCase)
            || ApiKey.StartsWith("test_", StringComparison.Ordinal) != sandbox || string.IsNullOrWhiteSpace(SecretKey) || SecretKey.Any(char.IsWhiteSpace)
            || (!sandbox && (string.IsNullOrWhiteSpace(MerchantName) || MerchantName.EndsWith(" SANDBOX", StringComparison.OrdinalIgnoreCase))))
            throw new OperacionException(503, "Configura las credenciales y el comercio de Clip para el entorno seleccionado.");
    }
}

public sealed record ConsultaClipSandbox(Guid Id, decimal Importe, string Moneda, string Estado, string Codigo, bool Aprobado, string? AutenticacionUrl, string? ReferenciaExterna = null, DateTime? AprobadoEnUtc = null);

/// <summary>Consulta verificada a Clip. Conserva la entrada de diagnóstico solo para Sandbox; nunca aplica pagos al negocio.</summary>
public sealed class ClipSandboxService(IHttpClientFactory clients, IOptions<ClipSandboxOptions> options)
{
    public async Task<ConsultaClipSandbox> ConsultarAsync(Guid id, CancellationToken ct)
    {
        if (options.Value.Environment != EntornoClip.Sandbox) throw new OperacionException(404, "La herramienta Sandbox no está disponible en este entorno.");
        return await ConsultarPagoAsync(id, ct);
    }

    public async Task<ConsultaClipSandbox> ConsultarPagoAsync(Guid id, CancellationToken ct)
    {
        var config = options.Value;
        if (!config.Enabled) throw new OperacionException(404, "Clip no está habilitado.");
        config.ValidarCredenciales();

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
            // Verificar el entorno del comercio y, en producción, el nombre configurado expresamente.
            var merchant = root.GetProperty("affiliation").GetProperty("merchant_name").GetString();
            var comercioValido = merchant is not null && (config.Environment == EntornoClip.Sandbox
                ? merchant.EndsWith(" SANDBOX", StringComparison.OrdinalIgnoreCase)
                : !merchant.EndsWith(" SANDBOX", StringComparison.OrdinalIgnoreCase) && merchant == config.MerchantName);
            if (!comercioValido
                || root.GetProperty("id").GetGuid() != id || root.GetProperty("currency").GetString() != "MXN")
                throw new OperacionException(502, "La respuesta no corresponde al pago o comercio de Clip configurado.");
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
                root.TryGetProperty("external_reference", out var reference) ? reference.GetString() : null,
                root.TryGetProperty("approved_at", out var fecha) && fecha.ValueKind==JsonValueKind.String && fecha.TryGetDateTimeOffset(out var fechaAprobada) ? fechaAprobada.UtcDateTime : null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new OperacionException(504, "Clip tardó demasiado en responder."); }
        catch (HttpRequestException) { throw new OperacionException(502, "No se pudo conectar con Clip."); }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        { throw new OperacionException(502, "Respuesta de Clip inválida."); }
    }
}
