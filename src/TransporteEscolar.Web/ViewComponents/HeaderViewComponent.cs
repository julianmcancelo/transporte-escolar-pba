using Microsoft.AspNetCore.Mvc;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.ViewComponents;

public sealed record HeaderNavItem(
    string Page,
    string Label,
    string IconKey,
    bool IsActive,
    bool IsPrimaryCta = false,
    int? BadgeCount = null);

public sealed record HeaderViewModel(
    bool EstaAutenticado,
    string NombreUsuario,
    string EmailUsuario,
    string RolUsuario,
    string Iniciales,
    bool EsAdministrador,
    bool EstaEnIngresar,
    IReadOnlyList<HeaderNavItem> Navegacion,
    bool EsContribuyente = false);

/// <summary>
/// Complemento independiente del encabezado institucional y navegación principal.
/// Se invoca desde _Layout o cualquier vista mediante &lt;vc:header /&gt;.
/// </summary>
public sealed class HeaderViewComponent(IHabilitacionesWebService habilitacionesService) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var rutaActual = HttpContext.Request.Path.Value ?? "/";

        bool EsRuta(string prefijo) => prefijo == "/"
            ? rutaActual == "/" || rutaActual.Equals("/Index", StringComparison.OrdinalIgnoreCase)
            : rutaActual.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase);

        var autenticado = UserClaimsPrincipal.Identity?.IsAuthenticated == true;
        var ctx = ServicioAutorizacion.ObtenerContexto(UserClaimsPrincipal);
        var nombre = !string.IsNullOrWhiteSpace(ctx.Nombre)
            ? ctx.Nombre
            : (UserClaimsPrincipal.Identity?.Name ?? "Usuario");
        var email = ctx.Email;
        var rol = string.IsNullOrWhiteSpace(ctx.Rol) ? RolesSistema.Consulta : ctx.Rol;
        var partido = ctx.Partido;
        var rolConJurisdiccion = ctx.EsContribuyente
            ? rol
            : (string.IsNullOrWhiteSpace(partido) ? $"{rol} · Provincia" : $"{rol} · {partido}");
        var puedeGestionarUsuarios = ServicioAutorizacion.TienePermiso(UserClaimsPrincipal, PermisosSistema.UsuariosGestionar);
        var estaEnIngresar = rutaActual.StartsWith("/Cuenta/Ingresar", StringComparison.OrdinalIgnoreCase);

        IReadOnlyList<HeaderNavItem> navegacion = [];
        if (autenticado)
        {
            if (ctx.EsContribuyente)
            {
                navegacion =
                [
                    new("/MiHabilitacion", "Mi Habilitación", "habilitaciones", EsRuta("/MiHabilitacion"))
                ];
            }
            else
            {
                var dashboard = habilitacionesService.ObtenerDashboard(partido);
                var pendientes = dashboard.EnTramite + dashboard.Observadas;

                var items = new List<HeaderNavItem>
                {
                    new("/Index", "Tablero", "tablero", EsRuta("/")),
                    new("/Habilitaciones/Index", "Habilitaciones", "habilitaciones",
                        EsRuta("/Habilitaciones") && !EsRuta("/Habilitaciones/Crear"),
                        BadgeCount: pendientes > 0 ? pendientes : null),
                    new("/Personas/Index", "Personas", "personas", EsRuta("/Personas")),
                    new("/Vehiculos/Index", "Vehículos", "vehiculos", EsRuta("/Vehiculos")),
                    new("/Colegios/Index", "Colegios", "colegios", EsRuta("/Colegios")),
                };

                if (puedeGestionarUsuarios)
                {
                    items.Add(new("/Usuarios/Index", "Usuarios", "usuarios", EsRuta("/Usuarios")));
                    items.Add(new("/Notificaciones/Index", "Notificaciones", "notificaciones", EsRuta("/Notificaciones")));
                }

                if (ServicioAutorizacion.TienePermiso(UserClaimsPrincipal, PermisosSistema.ExpedientesCrear))
                {
                    items.Add(new("/Habilitaciones/Crear", "+ Nueva solicitud", "nueva",
                        EsRuta("/Habilitaciones/Crear"), IsPrimaryCta: true));
                }

                navegacion = items;
            }
        }

        var modelo = new HeaderViewModel(
            autenticado,
            nombre,
            email,
            rolConJurisdiccion,
            ObtenerIniciales(nombre),
            puedeGestionarUsuarios,
            estaEnIngresar,
            navegacion,
            ctx.EsContribuyente);

        return View(modelo);
    }

    private static string ObtenerIniciales(string nombre)
    {
        var partes = nombre
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (partes.Length >= 2)
        {
            return string.Concat(char.ToUpperInvariant(partes[0][0]), char.ToUpperInvariant(partes[1][0]));
        }

        if (partes.Length == 1 && partes[0].Length >= 2)
        {
            return string.Concat(char.ToUpperInvariant(partes[0][0]), char.ToUpperInvariant(partes[0][1]));
        }

        if (partes.Length == 1 && partes[0].Length == 1)
        {
            return char.ToUpperInvariant(partes[0][0]).ToString();
        }

        return "US";
    }
}
