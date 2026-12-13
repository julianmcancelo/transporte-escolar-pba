using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages;

[Authorize]
public sealed class MiHabilitacionModel(IHabilitacionesWebService habilitaciones) : PageModel
{
    public string? CuitCuilUsuario { get; private set; }
    public bool SinCuitVinculado { get; private set; }
    public IReadOnlyList<ExpedienteContribuyenteVm> Expedientes { get; private set; } = [];

    public IActionResult OnGet()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.MiHabilitacionVer))
        {
            return Forbid();
        }

        CuitCuilUsuario = User.ObtenerCuitCuil();
        if (string.IsNullOrWhiteSpace(CuitCuilUsuario))
        {
            SinCuitVinculado = true;
            Expedientes = [];
            return Page();
        }

        var items = habilitaciones.ListarPorTitularCuit(CuitCuilUsuario);
        Expedientes = items.Select(h =>
        {
            var eval = CredencialHabilitacionUi.Evaluar(h);
            var presentados = h.Checklist.Count(c => c.Presentado);
            var total = h.Checklist.Count;
            var porcentaje = total > 0 ? (int)Math.Round(presentados * 100.0 / total) : 0;
            return new ExpedienteContribuyenteVm(
                h,
                eval,
                DetalleExpedienteUi.ObtenerPillEstado(h.Estado),
                presentados,
                total,
                porcentaje);
        }).ToList();

        return Page();
    }

    public sealed record ExpedienteContribuyenteVm(
        HabilitacionDetalleDto Habilitacion,
        CredencialEvaluacionDto Evaluacion,
        PillEstadoDetalle PillEstado,
        int DocumentosPresentados,
        int DocumentosTotal,
        int PorcentajeChecklist);
}
