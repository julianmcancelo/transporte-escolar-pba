using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

[Authorize]
public sealed class ConfirmacionModel(IHabilitacionesWebService servicio) : PageModel
{
    public HabilitacionDetalleDto Habilitacion { get; private set; } = default!;
    public bool EsPresentada { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;

    public IActionResult OnGet(string id)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null) return NotFound();

        Habilitacion = item;
        EsPresentada = item.Estado == EstadoHabilitacion.PRESENTADA;
        Titulo = EsPresentada ? "¡Solicitud presentada!" : "¡Solicitud guardada!";
        Texto = EsPresentada
            ? "El expediente quedó en estado Presentada y ya puede tomarse en revisión."
            : "Quedó como borrador. Podés completar lo pendiente desde el expediente.";

        return Page();
    }
}
