using System.Security.Claims;
using System.Text;
using TransporteEscolar.Web.Models;

namespace TransporteEscolar.Web.Security;

public sealed record ContextoUsuario(
    string UserId,
    string Nombre,
    string Email,
    string Rol,
    string? Partido,
    string? CuitCuil,
    bool EsSuperAdmin,
    bool EsAdminPartido,
    bool EsContribuyente);

public static class ServicioAutorizacion
{
    public static ContextoUsuario ObtenerContexto(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true)
        {
            return new ContextoUsuario(
                UserId: string.Empty,
                Nombre: string.Empty,
                Email: string.Empty,
                Rol: string.Empty,
                Partido: null,
                CuitCuil: null,
                EsSuperAdmin: false,
                EsAdminPartido: false,
                EsContribuyente: false);
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub")
            ?? string.Empty;

        var nombre = user.FindFirstValue(ClaimTypes.Name)
            ?? user.FindFirstValue("name")
            ?? string.Empty;

        var email = user.FindFirstValue(ClaimTypes.Email)
            ?? user.FindFirstValue("email")
            ?? string.Empty;

        var rol = (user.FindFirstValue(ClaimTypes.Role)
            ?? user.FindFirstValue("role")
            ?? string.Empty).Trim();

        var partidoRaw = user.FindFirstValue("partido");
        var partido = string.IsNullOrWhiteSpace(partidoRaw) ? null : partidoRaw.Trim();

        var cuitRaw = user.FindFirstValue("cuit_cuil");
        var cuitCuil = string.IsNullOrWhiteSpace(cuitRaw) ? null : cuitRaw.Trim();

        var esSuperAdmin = rol.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)
            || rol.Equals("Administrador", StringComparison.OrdinalIgnoreCase);

        var esAdminPartido = rol.Equals("AdminPartido", StringComparison.OrdinalIgnoreCase);
        var esContribuyente = rol.Equals("Contribuyente", StringComparison.OrdinalIgnoreCase);

        return new ContextoUsuario(
            UserId: userId,
            Nombre: nombre,
            Email: email,
            Rol: rol,
            Partido: partido,
            CuitCuil: cuitCuil,
            EsSuperAdmin: esSuperAdmin,
            EsAdminPartido: esAdminPartido,
            EsContribuyente: esContribuyente);
    }

    public static bool TienePermiso(ClaimsPrincipal? user, string permiso)
    {
        var ctx = ObtenerContexto(user);
        return PermisosSistema.TienePermiso(ctx.Rol, permiso);
    }

    public static bool PuedeAccederPartido(ClaimsPrincipal? user, string? partidoRecurso)
    {
        var ctx = ObtenerContexto(user);
        if (string.IsNullOrEmpty(ctx.Rol))
            return false;

        if (ctx.EsSuperAdmin)
            return true;

        var partidoUsuarioNorm = DetalleExpedienteUi.NormalizarTextoBusqueda(ctx.Partido);
        if (string.IsNullOrEmpty(partidoUsuarioNorm))
            return false;

        var partidoRecursoNorm = DetalleExpedienteUi.NormalizarTextoBusqueda(partidoRecurso);
        if (string.IsNullOrEmpty(partidoRecursoNorm))
            return false;

        return partidoUsuarioNorm.Equals(partidoRecursoNorm, StringComparison.Ordinal);
    }

    public static bool PuedeVerHabilitacion(ClaimsPrincipal? user, HabilitacionDetalleDto h)
    {
        ArgumentNullException.ThrowIfNull(h);

        var ctx = ObtenerContexto(user);
        if (string.IsNullOrEmpty(ctx.Rol))
            return false;

        if (ctx.EsSuperAdmin)
            return true;

        if (ctx.EsContribuyente)
        {
            var cuitUsuario = SoloDigitos(ctx.CuitCuil);
            var cuitHabilitacion = SoloDigitos(h.CuitCuil);
            return !string.IsNullOrEmpty(cuitUsuario)
                && cuitUsuario.Equals(cuitHabilitacion, StringComparison.Ordinal);
        }

        return PuedeAccederPartido(user, h.Partido);
    }

    public static bool PuedeGestionarUsuario(ClaimsPrincipal? actor, string rolObjetivo, string? partidoObjetivo)
    {
        var ctx = ObtenerContexto(actor);
        if (string.IsNullOrEmpty(ctx.Rol))
            return false;

        if (ctx.EsSuperAdmin)
            return true;

        if (!ctx.EsAdminPartido)
            return false;

        var rolObj = (rolObjetivo ?? string.Empty).Trim();
        if (rolObj.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)
            || rolObj.Equals("Administrador", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return PuedeAccederPartido(actor, partidoObjetivo);
    }

    public static string? ObtenerPartidoEfectivo(ClaimsPrincipal? user, string? partidoSolicitado = null)
    {
        var ctx = ObtenerContexto(user);
        if (ctx.EsSuperAdmin)
        {
            if (!string.IsNullOrWhiteSpace(partidoSolicitado))
            {
                return partidoSolicitado.Trim();
            }

            return ctx.Partido;
        }

        return ctx.Partido;
    }

    private static string SoloDigitos(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        var sb = new StringBuilder(texto.Length);
        foreach (var ch in texto)
        {
            if (char.IsDigit(ch))
                sb.Append(ch);
        }

        return sb.ToString();
    }
}
