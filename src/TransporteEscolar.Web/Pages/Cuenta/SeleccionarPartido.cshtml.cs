using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Pages.Habilitaciones;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Cuenta;

[Authorize]
public sealed class SeleccionarPartidoModel : PageModel
{
    public static readonly string[] PartidosFrecuentes =
    [
        "Lanús",
        "Avellaneda",
        "Lomas de Zamora",
        "Quilmes",
        "La Plata",
        "Almirante Brown"
    ];

    public bool EsSuperAdmin { get; private set; }
    public string NombreUsuario { get; private set; } = string.Empty;
    public string RolUsuario { get; private set; } = string.Empty;
    public string? PartidoActual { get; private set; }
    public IReadOnlyList<string> PartidosPermitidos { get; private set; } = [];
    public string? MensajeError { get; private set; }

    [BindProperty]
    public string? PartidoElegido { get; set; }

    public IActionResult OnGet()
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.EsContribuyente)
        {
            return RedirectToPage("/MiHabilitacion");
        }

        CargarContexto(ctx);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.EsContribuyente)
        {
            return RedirectToPage("/MiHabilitacion");
        }

        CargarContexto(ctx);

        var elegido = (PartidoElegido ?? string.Empty).Trim();
        if (ctx.EsSuperAdmin)
        {
            // SuperAdmin puede elegir "Todos" (vacío) o cualquier partido de PBA.
            if (!string.IsNullOrEmpty(elegido) &&
                !CrearModel.PartidosPba.Any(p =>
                    DetalleExpedienteUi.NormalizarTextoBusqueda(p) == DetalleExpedienteUi.NormalizarTextoBusqueda(elegido)))
            {
                MensajeError = "El partido seleccionado no es válido.";
                return Page();
            }
        }
        else
        {
            // Resto de los roles: estrictamente validado contra sus partidos permitidos.
            if (string.IsNullOrEmpty(elegido))
            {
                return Forbid();
            }

            var permitido = PartidosPermitidos.FirstOrDefault(p =>
                DetalleExpedienteUi.NormalizarTextoBusqueda(p) == DetalleExpedienteUi.NormalizarTextoBusqueda(elegido));

            if (permitido is null)
            {
                return Forbid();
            }

            elegido = permitido;
        }

        var nuevosClaims = User.Claims
            .Where(c => c.Type != ClaimsSistema.Partido)
            .ToList();
        nuevosClaims.Add(new Claim(ClaimsSistema.Partido, elegido));

        var identity = new ClaimsIdentity(nuevosClaims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                AllowRefresh = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        return RedirectToPage("/Index");
    }

    private void CargarContexto(ContextoUsuario ctx)
    {
        EsSuperAdmin = ctx.EsSuperAdmin;
        NombreUsuario = string.IsNullOrWhiteSpace(ctx.Nombre) ? ctx.Email : ctx.Nombre;
        RolUsuario = ctx.Rol;
        PartidoActual = ctx.Partido;
        PartidosPermitidos = ctx.EsSuperAdmin
            ? CrearModel.PartidosPba
            : User.ObtenerPartidosPermitidos();
    }
}
