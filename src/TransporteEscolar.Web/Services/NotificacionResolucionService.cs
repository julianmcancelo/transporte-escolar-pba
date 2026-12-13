using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TransporteEscolar.Web.Models;

namespace TransporteEscolar.Web.Services;

public sealed record ResultadoEnvioResolucion(bool EnviadoPorCorreo, string Canal, string Mensaje);

public interface INotificacionResolucionService
{
    ResultadoEnvioResolucion EnviarResolucion(
        HabilitacionDetalleDto habilitacion,
        string urlVerificacion,
        byte[]? pdfBytes,
        string? pdfNombre);

    ResultadoEnvioResolucion EnviarCodigoAccesoContribuyente(
        string correoDestino,
        string titularNombre,
        string codigo6Digitos);
}

public sealed class NotificacionResolucionService : INotificacionResolucionService
{
    private const string ResendEndpointDefault = "https://api.resend.com/emails";
    private const string RemitentePorDefecto = "Transporte Escolar <onboarding@resend.dev>";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory? _httpClientFactory;
    private readonly HttpClient? _httpClientDirecto;

    public NotificacionResolucionService(IConfiguration configuration, IHttpClientFactory? httpClientFactory = null)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    internal NotificacionResolucionService(IConfiguration configuration, HttpClient httpClientDirecto)
    {
        _configuration = configuration;
        _httpClientDirecto = httpClientDirecto;
    }

    public ResultadoEnvioResolucion EnviarResolucion(
        HabilitacionDetalleDto habilitacion,
        string urlVerificacion,
        byte[]? pdfBytes,
        string? pdfNombre)
    {
        if (string.IsNullOrWhiteSpace(habilitacion.CorreoElectronico))
        {
            return new ResultadoEnvioResolucion(
                false,
                "Portal /MiHabilitacion",
                "El titular no tiene correo electrónico registrado. La resolución quedó disponible en /MiHabilitacion.");
        }

        var resendApiKey = _configuration["RESEND_API_KEY"]?.Trim();
        if (!string.IsNullOrWhiteSpace(resendApiKey))
        {
            return EnviarPorResend(resendApiKey, habilitacion, urlVerificacion, pdfBytes, pdfNombre);
        }

        var host = _configuration["SMTP_HOST"]?.Trim();
        if (!string.IsNullOrWhiteSpace(host))
        {
            return EnviarPorSmtp(host, habilitacion, urlVerificacion, pdfBytes, pdfNombre);
        }

        return new ResultadoEnvioResolucion(
            false,
            "Portal /MiHabilitacion",
            $"Resolución disponibilizada en el portal del contribuyente para {habilitacion.CorreoElectronico} (correo no configurado en el servidor).");
    }

    public ResultadoEnvioResolucion EnviarCodigoAccesoContribuyente(
        string correoDestino,
        string titularNombre,
        string codigo6Digitos)
    {
        if (string.IsNullOrWhiteSpace(correoDestino))
        {
            return new ResultadoEnvioResolucion(false, "Sin correo", "El titular no tiene correo registrado.");
        }

        var resendApiKey = _configuration["RESEND_API_KEY"]?.Trim();
        if (string.IsNullOrWhiteSpace(resendApiKey))
        {
            return new ResultadoEnvioResolucion(false, "Resend no configurado", "El servicio de correo (Resend) no está configurado.");
        }

        try
        {
            var from = _configuration["RESEND_FROM"]?.Trim();
            if (string.IsNullOrWhiteSpace(from))
            {
                from = RemitentePorDefecto;
            }

            var endpoint = _configuration["RESEND_API_URL"]?.Trim();
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                endpoint = ResendEndpointDefault;
            }

            var titular = WebUtility.HtmlEncode(titularNombre);
            var codigo = WebUtility.HtmlEncode(codigo6Digitos);
            var asunto = $"Tu código de acceso: {codigo6Digitos} · Transporte Escolar";
            var texto =
                $"Hola {titularNombre},\n\n" +
                $"Tu código de acceso de un solo uso para consultar Mi Habilitación es: {codigo6Digitos}\n" +
                $"Válido por 10 minutos. Si no solicitaste este ingreso, ignorá este correo.\n\n" +
                $"Dirección General de Movilidad y Transporte · Res. 122/2018 PBA.";

            var html = $"""
            <!doctype html>
            <html lang="es-AR">
            <body style="margin:0;padding:24px;background:#F2F6F8;font-family:Arial,Helvetica,sans-serif;color:#1B2328;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:520px;margin:0 auto;background:#FFFFFF;border:1px solid #DCE3E8;border-radius:14px;overflow:hidden;">
                <tr>
                  <td style="background:#2B3034;padding:18px 24px;color:#FFFFFF;">
                    <div style="font-size:11px;letter-spacing:0.1em;text-transform:uppercase;color:#7FD3F7;font-weight:700;">Lanús Gobierno · Movilidad y Transporte</div>
                    <div style="font-size:18px;font-weight:700;margin-top:4px;">Código de acceso al Portal del Transportista</div>
                  </td>
                </tr>
                <tr><td style="height:4px;background:#009FE3;font-size:0;line-height:0;">&nbsp;</td></tr>
                <tr>
                  <td style="padding:24px;text-align:center;">
                    <p style="margin:0 0 12px;font-size:15px;text-align:left;">Hola <strong>{titular}</strong>,</p>
                    <p style="margin:0 0 20px;font-size:14px;color:#41505A;text-align:left;">Ingresá este código de 6 dígitos para ver tu habilitación, descargar tu resolución e imprimir tu constancia QR:</p>
                    <div style="display:inline-block;padding:14px 28px;border-radius:12px;background:#E3F3FB;border:2px solid #009FE3;font-family:'Courier New',monospace;font-size:32px;font-weight:700;letter-spacing:0.25em;color:#00507A;">{codigo}</div>
                    <p style="margin:20px 0 0;font-size:12px;color:#55616A;">Válido por 10 minutos · Uso único. Si no solicitaste este código, podés ignorar este mensaje.</p>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

            var payload = new ResendEmailRequest(from, [correoDestino.Trim()], asunto, html, texto, null);
            var client = _httpClientDirecto ?? _httpClientFactory?.CreateClient() ?? new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", resendApiKey);

            using var response = client.Send(request);
            if (response.IsSuccessStatusCode)
            {
                return new ResultadoEnvioResolucion(true, "Resend API", "Código enviado correctamente.");
            }

            var detalle = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (detalle.Length > 200) detalle = detalle[..200] + "…";
            return new ResultadoEnvioResolucion(false, "Error Resend", $"Resend devolvió HTTP {(int)response.StatusCode}: {detalle}");
        }
        catch (Exception ex)
        {
            return new ResultadoEnvioResolucion(false, "Error Resend", $"No se pudo enviar el código: {ex.Message}");
        }
    }

    private ResultadoEnvioResolucion EnviarPorResend(
        string apiKey,
        HabilitacionDetalleDto habilitacion,
        string urlVerificacion,
        byte[]? pdfBytes,
        string? pdfNombre)
    {
        try
        {
            var from = _configuration["RESEND_FROM"]?.Trim();
            if (string.IsNullOrWhiteSpace(from))
            {
                from = RemitentePorDefecto;
            }

            var endpoint = _configuration["RESEND_API_URL"]?.Trim();
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                endpoint = ResendEndpointDefault;
            }

            var asunto = ConstruirAsunto(habilitacion);
            var texto = ConstruirTextoPlano(habilitacion, urlVerificacion);
            var html = ConstruirHtml(habilitacion, urlVerificacion, pdfBytes is { Length: > 0 });

            List<ResendAttachment>? adjuntos = null;
            if (pdfBytes is { Length: > 0 })
            {
                adjuntos =
                [
                    new ResendAttachment(
                        string.IsNullOrWhiteSpace(pdfNombre) ? "resolucion.pdf" : pdfNombre,
                        Convert.ToBase64String(pdfBytes))
                ];
            }

            var payload = new ResendEmailRequest(
                from,
                [habilitacion.CorreoElectronico.Trim()],
                asunto,
                html,
                texto,
                adjuntos);

            var client = _httpClientDirecto ?? _httpClientFactory?.CreateClient() ?? new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = client.Send(request);
            if (response.IsSuccessStatusCode)
            {
                return new ResultadoEnvioResolucion(
                    true,
                    "Resend API + Portal",
                    $"Resolución enviada por correo a {habilitacion.CorreoElectronico} (vía Resend) y disponible en /MiHabilitacion.");
            }

            var detalleError = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (detalleError.Length > 220)
            {
                detalleError = detalleError[..220] + "…";
            }

            return new ResultadoEnvioResolucion(
                false,
                "Portal /MiHabilitacion (error Resend)",
                $"La resolución quedó disponible en /MiHabilitacion, pero Resend devolvió HTTP {(int)response.StatusCode}: {detalleError}");
        }
        catch (Exception ex)
        {
            return new ResultadoEnvioResolucion(
                false,
                "Portal /MiHabilitacion (error Resend)",
                $"La resolución quedó disponible en /MiHabilitacion, pero no se pudo contactar a Resend: {ex.Message}");
        }
    }

    private ResultadoEnvioResolucion EnviarPorSmtp(
        string host,
        HabilitacionDetalleDto habilitacion,
        string urlVerificacion,
        byte[]? pdfBytes,
        string? pdfNombre)
    {
        var user = _configuration["SMTP_USER"]?.Trim();
        var pass = _configuration["SMTP_PASS"]?.Trim();
        var from = _configuration["SMTP_FROM"]?.Trim();
        var port = int.TryParse(_configuration["SMTP_PORT"], out var p) ? p : 587;

        try
        {
            using var msg = new MailMessage
            {
                From = new MailAddress(string.IsNullOrWhiteSpace(from) ? (user ?? "notificaciones@transporte.gob.ar") : from, "Transporte Escolar · Movilidad y Transporte"),
                Subject = ConstruirAsunto(habilitacion),
                Body = ConstruirTextoPlano(habilitacion, urlVerificacion)
            };
            msg.To.Add(habilitacion.CorreoElectronico);

            if (pdfBytes is { Length: > 0 })
            {
                msg.Attachments.Add(new Attachment(new MemoryStream(pdfBytes), pdfNombre ?? "resolucion.pdf", "application/pdf"));
            }

            using var smtp = new SmtpClient(host, port)
            {
                EnableSsl = true
            };
            if (!string.IsNullOrWhiteSpace(user))
            {
                smtp.Credentials = new NetworkCredential(user, pass);
            }

            smtp.Send(msg);
            return new ResultadoEnvioResolucion(
                true,
                "Correo electrónico + Portal",
                $"Resolución enviada por correo a {habilitacion.CorreoElectronico} y disponible en /MiHabilitacion.");
        }
        catch (Exception ex)
        {
            return new ResultadoEnvioResolucion(
                false,
                "Portal /MiHabilitacion (error SMTP)",
                $"La resolución quedó disponible en /MiHabilitacion, pero no se pudo enviar el correo: {ex.Message}");
        }
    }

    private static string ConstruirAsunto(HabilitacionDetalleDto h) =>
        $"Habilitación Vigente · Expediente {h.NumeroExpediente} (Lic. {h.NumeroLicencia ?? "Art. 10"})";

    private static string ConstruirTextoPlano(HabilitacionDetalleDto h, string urlVerificacion)
    {
        var vigencia = h.VencimientoHabilitacion is { } v ? $"Hasta {v:dd/MM/yyyy}" : "Ciclo lectivo";
        return
            $"Estimado/a {h.TitularNombre},\n\n" +
            $"Le informamos que su trámite de habilitación de transporte escolar (Expediente {h.NumeroExpediente}) fue aprobado y se encuentra VIGENTE.\n" +
            $"• N° de Habilitación (Art. 10): {h.NumeroLicencia ?? "Asignada"}\n" +
            $"• N° de Resolución: {h.NumeroResolucion ?? h.NumeroExpediente}\n" +
            $"• Vigencia: {vigencia}\n" +
            $"• Verificación pública QR: {urlVerificacion}\n\n" +
            $"También puede descargar su resolución e imprimir su constancia QR desde /MiHabilitacion.\n\n" +
            $"Dirección General de Movilidad y Transporte · Res. 122/2018 PBA.";
    }

    private static string ConstruirHtml(HabilitacionDetalleDto h, string urlVerificacion, bool tieneAdjunto)
    {
        var titular = WebUtility.HtmlEncode(h.TitularNombre);
        var exp = WebUtility.HtmlEncode(h.NumeroExpediente);
        var lic = WebUtility.HtmlEncode(h.NumeroLicencia ?? "Asignada");
        var resol = WebUtility.HtmlEncode(h.NumeroResolucion ?? h.NumeroExpediente);
        var partido = WebUtility.HtmlEncode(h.Partido ?? "Lanús");
        var vigencia = WebUtility.HtmlEncode(h.VencimientoHabilitacion is { } v ? $"Hasta {v:dd/MM/yyyy}" : "Ciclo lectivo");
        var url = WebUtility.HtmlEncode(urlVerificacion);
        var notaAdjunto = tieneAdjunto
            ? "<p style=\"margin:16px 0 0;font-size:14px;color:#1E6B44;background:#E5F4EC;padding:10px 14px;border-radius:8px;font-weight:600;\">Se adjunta el documento oficial de la resolución en formato PDF.</p>"
            : string.Empty;

        return $"""
        <!doctype html>
        <html lang="es-AR">
        <body style="margin:0;padding:24px;background:#F2F6F8;font-family:Arial,Helvetica,sans-serif;color:#1B2328;">
          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:600px;margin:0 auto;background:#FFFFFF;border:1px solid #DCE3E8;border-radius:14px;overflow:hidden;">
            <tr>
              <td style="background:#2B3034;padding:20px 24px;color:#FFFFFF;">
                <div style="font-size:11px;letter-spacing:0.1em;text-transform:uppercase;color:#7FD3F7;font-weight:700;">Lanús Gobierno · Dirección General de Movilidad y Transporte</div>
                <div style="font-size:20px;font-weight:700;margin-top:4px;">Habilitación de Transporte Escolar Vigente</div>
              </td>
            </tr>
            <tr>
              <td style="height:4px;background:#009FE3;font-size:0;line-height:0;">&nbsp;</td>
            </tr>
            <tr>
              <td style="padding:24px;">
                <p style="margin:0 0 12px;font-size:15px;">Estimado/a <strong>{titular}</strong>,</p>
                <p style="margin:0 0 16px;font-size:14px;line-height:1.5;color:#41505A;">
                  Su trámite de habilitación de transporte escolar correspondiente al partido de <strong>{partido}</strong> fue finalizado y se encuentra <strong style="color:#1E6B44;">VIGENTE</strong> (Resolución N° 122/2018 PBA).
                </p>
                <table role="presentation" width="100%" cellspacing="0" cellpadding="8" style="background:#F2F6F8;border-radius:10px;font-size:14px;">
                  <tr><td style="color:#55616A;width:45%;">Expediente</td><td style="font-weight:700;">{exp}</td></tr>
                  <tr><td style="color:#55616A;">N° Habilitación (Art. 10)</td><td style="font-weight:700;">{lic}</td></tr>
                  <tr><td style="color:#55616A;">N° Resolución</td><td style="font-weight:700;">{resol}</td></tr>
                  <tr><td style="color:#55616A;">Vigencia</td><td style="font-weight:700;">{vigencia}</td></tr>
                </table>
                {notaAdjunto}
                <p style="margin:22px 0 8px;">
                  <a href="{url}" style="display:inline-block;background:#00699C;color:#FFFFFF;text-decoration:none;font-weight:700;font-size:14px;padding:12px 20px;border-radius:10px;">Verificar habilitación y QR</a>
                </p>
                <p style="margin:12px 0 0;font-size:12px;color:#55616A;">
                  También puede descargar la resolución e imprimir su constancia QR desde el portal del titular (<code>/MiHabilitacion</code>).
                </p>
              </td>
            </tr>
          </table>
        </body>
        </html>
        """;
    }

    private sealed record ResendEmailRequest(
        [property: JsonPropertyName("from")] string From,
        [property: JsonPropertyName("to")] string[] To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("html")] string Html,
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("attachments")] List<ResendAttachment>? Attachments);

    private sealed record ResendAttachment(
        [property: JsonPropertyName("filename")] string Filename,
        [property: JsonPropertyName("content")] string Content);
}
