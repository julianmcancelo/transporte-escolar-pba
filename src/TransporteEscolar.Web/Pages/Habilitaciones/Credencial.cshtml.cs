using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

[Authorize]
public sealed class CredencialModel(
    IHabilitacionesWebService servicio,
    IQrVerificacionService qrService) : PageModel
{
    public HabilitacionDetalleDto Habilitacion { get; private set; } = default!;
    public CredencialEvaluacionDto Evaluacion { get; private set; } = default!;
    public string UrlVerificacion { get; private set; } = string.Empty;
    public string QrSvg { get; private set; } = string.Empty;

    [TempData]
    public string? MensajeEstado { get; set; }

    public IActionResult OnGet(string id)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, item)) return Forbid();

        Habilitacion = item;
        var conductores = CredencialHabilitacionUi.ResolverVinculos(
            item.ConductoresAsignados,
            TempData?.Peek("Conductor_" + id) as string);
        var celadores = CredencialHabilitacionUi.ResolverVinculos(
            item.CeladoresAsignados,
            TempData?.Peek("Celador_" + id) as string);
        var colegios = CredencialHabilitacionUi.ResolverVinculos(
            item.ColegiosAsignados,
            TempData?.Peek("Colegio_" + id) as string);

        Evaluacion = CredencialHabilitacionUi.Evaluar(item, conductores, celadores, colegios);

        UrlVerificacion = Request?.Host.HasValue == true
            ? $"{Request.Scheme}://{Request.Host}/Verificar/{Evaluacion.CodigoVerificacion}"
            : $"/Verificar/{Evaluacion.CodigoVerificacion}";

        QrSvg = qrService.GenerarSvg(
            UrlVerificacion,
            $"Código QR de verificación {Evaluacion.CodigoVerificacion}");

        return Page();
    }

    public IActionResult OnPostRegistrarImpresion(string id)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, item)) return Forbid();
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.Rol.Equals(RolesSistema.Consulta, StringComparison.OrdinalIgnoreCase)) return Forbid();

        var conductores = CredencialHabilitacionUi.ResolverVinculos(
            item.ConductoresAsignados,
            TempData?.Peek("Conductor_" + id) as string);
        var celadores = CredencialHabilitacionUi.ResolverVinculos(
            item.CeladoresAsignados,
            TempData?.Peek("Celador_" + id) as string);
        var colegios = CredencialHabilitacionUi.ResolverVinculos(
            item.ColegiosAsignados,
            TempData?.Peek("Colegio_" + id) as string);

        var eval = CredencialHabilitacionUi.Evaluar(item, conductores, celadores, colegios);
        var usuario = User?.Identity?.Name ?? "operador.web";

        var registrada = eval.EsValida && servicio.RegistrarImpresionCredencial(
            id,
            eval.CodigoVerificacion,
            eval.NumeroLicenciaTexto,
            usuario);

        var mensaje = registrada
            ? $"Impresión registrada en la auditoría ({eval.CodigoVerificacion})."
            : "Vista previa sin validez oficial (no se registra emisión).";

        var esAjax = string.Equals(
            Request?.Headers.XRequestedWith.ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase)
            || (Request?.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase) == true);

        if (esAjax)
        {
            return new JsonResult(new { registrada, mensaje });
        }

        MensajeEstado = mensaje;
        return RedirectToPage("/Habilitaciones/Credencial", new { id });
    }
}
