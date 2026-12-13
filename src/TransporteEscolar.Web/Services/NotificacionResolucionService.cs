using System.Net;
using System.Net.Mail;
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
}

public sealed class NotificacionResolucionService(IConfiguration configuration) : INotificacionResolucionService
{
    public ResultadoEnvioResolucion EnviarResolucion(
        HabilitacionDetalleDto habilitacion,
        string urlVerificacion,
        byte[]? pdfBytes,
        string? pdfNombre)
    {
        var host = configuration["SMTP_HOST"]?.Trim();
        var user = configuration["SMTP_USER"]?.Trim();
        var pass = configuration["SMTP_PASS"]?.Trim();
        var from = configuration["SMTP_FROM"]?.Trim();
        var port = int.TryParse(configuration["SMTP_PORT"], out var p) ? p : 587;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(habilitacion.CorreoElectronico))
        {
            return new ResultadoEnvioResolucion(
                false,
                "Portal /MiHabilitacion",
                $"Resolución disponibilizada en el portal del contribuyente para {habilitacion.CorreoElectronico} (SMTP no configurado en el servidor).");
        }

        try
        {
            using var msg = new MailMessage
            {
                From = new MailAddress(string.IsNullOrWhiteSpace(from) ? (user ?? "notificaciones@transporte.gob.ar") : from, "Transporte Escolar · Movilidad y Transporte"),
                Subject = $"Habilitación Vigente · Expediente {habilitacion.NumeroExpediente} (Lic. {habilitacion.NumeroLicencia})",
                Body =
                    $"Estimado/a {habilitacion.TitularNombre},\n\n" +
                    $"Le informamos que su trámite de habilitación de transporte escolar (Expediente {habilitacion.NumeroExpediente}) fue aprobado y se encuentra VIGENTE.\n" +
                    $"• N° de Habilitación (Art. 10): {habilitacion.NumeroLicencia}\n" +
                    $"• N° de Resolución: {habilitacion.NumeroResolucion ?? habilitacion.NumeroExpediente}\n" +
                    $"• Vigencia: {(habilitacion.VencimientoHabilitacion is { } v ? $"Hasta {v:dd/MM/yyyy}" : "Ciclo lectivo")}\n" +
                    $"• Verificación pública QR: {urlVerificacion}\n\n" +
                    $"También puede descargar su resolución e imprimir su constancia QR desde /MiHabilitacion.\n\n" +
                    $"Dirección General de Movilidad y Transporte · Res. 122/2018 PBA."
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
}
