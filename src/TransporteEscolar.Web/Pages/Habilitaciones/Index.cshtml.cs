using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

public sealed class IndexModel(IHabilitacionesWebService servicio) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    [BindProperty(SupportsGet = true)]
    public EstadoHabilitacion? Estado { get; set; }

    public IReadOnlyList<HabilitacionResumenDto> Habilitaciones { get; private set; } = [];

    public void OnGet()
    {
        Habilitaciones = servicio.Listar(Estado, Busqueda);
    }

    public PartialViewResult OnGetFiltrar()
    {
        Habilitaciones = servicio.Listar(Estado, Busqueda);
        return Partial("_TablaHabilitaciones", Habilitaciones);
    }
}
