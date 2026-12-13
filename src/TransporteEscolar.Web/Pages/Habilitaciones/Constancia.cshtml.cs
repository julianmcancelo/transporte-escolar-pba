using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

[Authorize]
public sealed class ConstanciaModel(
    IHabilitacionesWebService servicio,
    IQrVerificacionService qrService) : PageModel
{
    public HabilitacionDetalleDto Habilitacion { get; private set; } = default!;
    public CredencialEvaluacionDto Evaluacion { get; private set; } = default!;
    public string QrSvg { get; private set; } = string.Empty;
    public string UrlVerificacion { get; private set; } = string.Empty;
    public bool RecienEmitida { get; private set; }

    public IActionResult OnGet(string id, bool emitida = false)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, item)) return Forbid();

        Habilitacion = item;
        Evaluacion = CredencialHabilitacionUi.Evaluar(item);
        RecienEmitida = emitida;

        var scheme = string.IsNullOrWhiteSpace(Request?.Scheme) ? "https" : Request.Scheme;
        var host = Request?.Host.HasValue == true ? Request.Host.Value : "transporte.lanus.gob.ar";
        UrlVerificacion = $"{scheme}://{host}/Verificar/{Evaluacion.CodigoVerificacion}";
        QrSvg = qrService.GenerarSvg(UrlVerificacion, Evaluacion.CodigoVerificacion);

        return Page();
    }
}
