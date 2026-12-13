namespace TransporteEscolar.Web.Security;

public static class PermisosSistema
{
    public const string ExpedientesVer = "expedientes.ver";
    public const string ExpedientesCrear = "expedientes.crear";
    public const string ExpedientesRevisar = "expedientes.revisar";
    public const string ExpedientesResolver = "expedientes.resolver";
    public const string PadronVer = "padron.ver";
    public const string PadronEditar = "padron.editar";
    public const string UsuariosGestionar = "usuarios.gestionar";
    public const string MiHabilitacionVer = "mi_habilitacion.ver";

    public static bool TienePermiso(string? rol, string permiso)
    {
        if (string.IsNullOrWhiteSpace(rol) || string.IsNullOrWhiteSpace(permiso))
            return false;

        var rolNormalizado = rol.Trim();

        if (rolNormalizado.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)
            || rolNormalizado.Equals("Administrador", StringComparison.OrdinalIgnoreCase)
            || rolNormalizado.Equals("AdminPartido", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (rolNormalizado.Equals("Revisor", StringComparison.OrdinalIgnoreCase))
        {
            return permiso is ExpedientesVer or ExpedientesRevisar or PadronVer;
        }

        if (rolNormalizado.Equals("Operador", StringComparison.OrdinalIgnoreCase))
        {
            return permiso is ExpedientesVer or ExpedientesCrear or PadronVer or PadronEditar;
        }

        if (rolNormalizado.Equals("Consulta", StringComparison.OrdinalIgnoreCase))
        {
            return permiso is ExpedientesVer or PadronVer;
        }

        if (rolNormalizado.Equals("Contribuyente", StringComparison.OrdinalIgnoreCase))
        {
            return permiso is MiHabilitacionVer;
        }

        return false;
    }
}
