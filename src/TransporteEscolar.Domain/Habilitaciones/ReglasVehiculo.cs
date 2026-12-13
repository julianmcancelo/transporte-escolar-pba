namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Reglas de cupo, antigüedad de ingreso y vida útil de unidades.
/// Fuente: Res. 122/2018, arts. 6, 8, 9 y 10.
/// </summary>
public static class ReglasVehiculo
{
    public const int CupoPersonaFisica = 2;
    public const int AntiguedadMaximaIngreso = 16;
    public const int VidaUtilMaxima = 22;

    public static void ValidarCupo(TipoTitular tipoTitular, int cantidadActual)
    {
        if (tipoTitular == TipoTitular.PersonaFisica && cantidadActual >= CupoPersonaFisica)
        {
            throw new ReglasDominioException(
                "CUPO_EXCEDIDO",
                $"Una persona física puede habilitar un máximo de {CupoPersonaFisica} unidades.",
                "Res. 122/2018, art. 6");
        }
    }

    public static void ValidarDatosBasicos(string dominio, int asientos, int anioInscripcion)
    {
        if (string.IsNullOrWhiteSpace(dominio) || dominio.Trim().Length is < 6 or > 10)
        {
            throw new ReglasDominioException(
                "DOMINIO_INVALIDO",
                "El dominio de la unidad no tiene un formato válido.",
                "Res. 122/2018, Anexo I");
        }

        if (asientos <= 0)
        {
            throw new ReglasDominioException(
                "ASIENTOS_INVALIDOS",
                "La cantidad de asientos debe ser mayor a cero.",
                "Res. 122/2018, Anexo I, art. 12");
        }

        if (anioInscripcion is < 1950 or > 2100)
        {
            throw new ReglasDominioException(
                "ANIO_INSCRIPCION_INVALIDO",
                "El año de inscripción inicial debe estar entre 1950 y 2100.",
                "Res. 122/2018, arts. 8 y 10");
        }
    }

    public static void ValidarAntiguedad(
        int anioInscripcion,
        int anioEvaluacion,
        bool esRenovacionComunalConExcepcion = false,
        int? vidaUtilExcepcionParametrizada = null)
    {
        var antiguedad = anioEvaluacion - anioInscripcion;
        var limiteVidaUtil = vidaUtilExcepcionParametrizada ?? VidaUtilMaxima;

        if (antiguedad >= limiteVidaUtil)
        {
            throw new ReglasDominioException(
                "VIDA_UTIL_AGOTADA",
                $"La unidad alcanzó los {antiguedad} años y supera la vida útil máxima de {limiteVidaUtil} años (baja definitiva).",
                "Res. 122/2018, art. 8");
        }

        if (antiguedad > AntiguedadMaximaIngreso && !esRenovacionComunalConExcepcion)
        {
            throw new ReglasDominioException(
                "ANTIGUEDAD_INGRESO_EXCEDIDA",
                $"La unidad tiene {antiguedad} años y supera el máximo de {AntiguedadMaximaIngreso} años para ingresar.",
                "Res. 122/2018, arts. 8 y 10");
        }
    }
}
