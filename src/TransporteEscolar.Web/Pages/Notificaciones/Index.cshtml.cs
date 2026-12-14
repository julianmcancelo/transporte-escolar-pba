using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Notificaciones;

public sealed class IndexModel(INotificacionesPushService notificacionesService) : PageModel
{
    [BindProperty]
    public string Titulo { get; set; } = string.Empty;

    [BindProperty]
    public string Mensaje { get; set; } = string.Empty;

    [BindProperty]
    public string Tipo { get; set; } = "INFO";

    [BindProperty]
    public string AlcanceDestino { get; set; } = "TODOS";

    [BindProperty]
    public string? DestinatarioCuit { get; set; }

    public IReadOnlyList<NotificacionPushDto> Historial { get; private set; } = [];
    public string? ExitoMensaje { get; private set; }
    public string? ErrorMensaje { get; private set; }

    public IActionResult OnGet()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.UsuariosGestionar))
        {
            return RedirectToPage("/Cuenta/Denegado");
        }

        CargarHistorial();
        return Page();
    }

    public IActionResult OnPostEnviar()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.UsuariosGestionar))
        {
            return RedirectToPage("/Cuenta/Denegado");
        }

        if (string.IsNullOrWhiteSpace(Titulo) || string.IsNullOrWhiteSpace(Mensaje))
        {
            ErrorMensaje = "Completá el título y el mensaje de la notificación.";
            CargarHistorial();
            return Page();
        }

        var destino = string.Equals(AlcanceDestino, "INDIVIDUAL", StringComparison.OrdinalIgnoreCase)
            ? DestinatarioCuit
            : "TODOS";

        if (string.Equals(AlcanceDestino, "INDIVIDUAL", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(destino))
        {
            ErrorMensaje = "Ingresá el DNI o CUIT/CUIL del transportista destinatario.";
            CargarHistorial();
            return Page();
        }

        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        var partido = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        var enviada = notificacionesService.Enviar(
            Titulo,
            Mensaje,
            Tipo,
            destino,
            partido,
            ctx.Nombre);

        ExitoMensaje = enviada.DestinatarioCuit == "TODOS"
            ? $"Notificación enviada a todos los transportistas ({enviada.Partido})."
            : $"Notificación enviada al DNI/CUIT {enviada.DestinatarioCuit}.";

        Titulo = string.Empty;
        Mensaje = string.Empty;
        DestinatarioCuit = string.Empty;
        CargarHistorial();
        return Page();
    }

    private void CargarHistorial()
    {
        var partido = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        Historial = notificacionesService.ListarTodas(partido);
    }
}
