using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Persistence;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

[Authorize]
public sealed class ConfirmacionModel(
    IHabilitacionesWebService servicio,
    IQrVerificacionService? qrService = null,
    INotificacionResolucionService? notificacionService = null,
    IAlmacenamientoResoluciones? almacenamientoResoluciones = null) : PageModel
{
    public HabilitacionDetalleDto Habilitacion { get; private set; } = default!;
    public bool EsPresentada { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;
    public string CodigoVerificacion { get; private set; } = string.Empty;
    public string UrlVerificacion { get; private set; } = string.Empty;
    public string QrSvg { get; private set; } = string.Empty;

    [TempData]
    public string? MensajeEnvio { get; set; }

    [TempData]
    public bool EnvioExitoso { get; set; }

    public IActionResult OnGet(string id)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null) return NotFound();
        if (User?.Identity?.IsAuthenticated == true && !ServicioAutorizacion.PuedeVerHabilitacion(User, item))
        {
            return Forbid();
        }

        CargarModelo(item);
        return Page();
    }

    public IActionResult OnPostEnviarCorreo(string id)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, item))
        {
            return Forbid();
        }
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.Rol.Equals(RolesSistema.Consulta, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var eval = CredencialHabilitacionUi.Evaluar(item);
        var scheme = string.IsNullOrWhiteSpace(Request?.Scheme) ? "https" : Request.Scheme;
        var host = Request?.Host.HasValue == true ? Request.Host.Value : "transporte.lanus.gob.ar";
        var urlVerif = $"{scheme}://{host}/Verificar/{eval.CodigoVerificacion}";

        byte[]? pdfBytes = null;
        string? pdfNombre = null;
        if (!string.IsNullOrWhiteSpace(item.ResolucionPdfClave) && almacenamientoResoluciones is not null)
        {
            pdfBytes = almacenamientoResoluciones.ObtenerPdf(item.ResolucionPdfClave);
            pdfNombre = item.ResolucionPdfNombre ?? "resolucion.pdf";
        }

        var resultado = notificacionService is not null
            ? notificacionService.EnviarResolucion(item, urlVerif, pdfBytes, pdfNombre)
            : new ResultadoEnvioResolucion(false, "Portal /MiHabilitacion", "Servicio de correo no disponible.");
        servicio.RegistrarEnvioResolucion(
            id,
            resultado.Canal,
            item.CorreoElectronico,
            User?.Identity?.Name ?? "operador");

        MensajeEnvio = resultado.Mensaje;
        EnvioExitoso = resultado.EnviadoPorCorreo;
        return RedirectToPage(new { id });
    }

    private void CargarModelo(HabilitacionDetalleDto item)
    {
        Habilitacion = item;
        EsPresentada = item.Estado == EstadoHabilitacion.PRESENTADA;
        Titulo = EsPresentada ? "¡Solicitud presentada!" : "¡Solicitud guardada!";
        Texto = EsPresentada
            ? "El expediente quedó en estado Presentada y ya puede tomarse en revisión."
            : "Quedó como borrador. Podés completar lo pendiente desde el expediente.";

        var eval = CredencialHabilitacionUi.Evaluar(item);
        CodigoVerificacion = eval.CodigoVerificacion;
        var scheme = string.IsNullOrWhiteSpace(Request?.Scheme) ? "https" : Request.Scheme;
        var host = Request?.Host.HasValue == true ? Request.Host.Value : "transporte.lanus.gob.ar";
        UrlVerificacion = $"{scheme}://{host}/Verificar/{CodigoVerificacion}";
        QrSvg = (qrService ?? new QrVerificacionService()).GenerarSvg(UrlVerificacion, CodigoVerificacion);
    }
}
