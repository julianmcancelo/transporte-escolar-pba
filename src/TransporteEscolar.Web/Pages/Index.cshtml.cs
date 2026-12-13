using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages;

public sealed class IndexModel(IHabilitacionesWebService servicio) : PageModel
{
    public DashboardResumenDto Resumen { get; private set; } = default!;

    public void OnGet()
    {
        Resumen = servicio.ObtenerDashboard(User.ObtenerPartidoJurisdiccion());
    }
}
