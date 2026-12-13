namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Reglas de viajes especiales escolares.
/// Fuente: Res. 122/2018, Anexo I, art. 3.
/// </summary>
public static class ReglasViajeEspecial
{
    public const int DistanciaMaximaKm = 200;

    public static int CalcularAdultosRequeridos(int cantidadAlumnos)
    {
        if (cantidadAlumnos <= 0)
        {
            throw new ReglasDominioException(
                "ALUMNOS_INVALIDO",
                "Debe haber al menos un alumno en el viaje especial.",
                "Res. 122/2018, Anexo I, art. 3");
        }

        return (int)Math.Ceiling(cantidadAlumnos / 10.0);
    }

    public static void ValidarViaje(
        int distanciaKm,
        bool tieneLicenciaExcursionClaseA,
        int cantidadAlumnos,
        int cantidadAdultos,
        int asientosUnidad)
    {
        if (distanciaKm > DistanciaMaximaKm && !tieneLicenciaExcursionClaseA)
        {
            throw new ReglasDominioException(
                "LICENCIA_EXCURSION_REQUERIDA",
                $"Los viajes de más de {DistanciaMaximaKm} km requieren licencia especial Excursión Clase A.",
                "Res. 122/2018, Anexo I, art. 3");
        }

        var adultosMinimos = CalcularAdultosRequeridos(cantidadAlumnos);
        if (cantidadAdultos < adultosMinimos)
        {
            throw new ReglasDominioException(
                "ADULTOS_INSUFICIENTES",
                $"Se requieren al menos {adultosMinimos} adultos acompañantes para {cantidadAlumnos} alumnos.",
                "Res. 122/2018, Anexo I, art. 3");
        }

        if (cantidadAlumnos + cantidadAdultos > asientosUnidad)
        {
            throw new ReglasDominioException(
                "CAPACIDAD_EXCEDIDA",
                $"El total de ocupantes ({cantidadAlumnos + cantidadAdultos}) supera los {asientosUnidad} asientos de la unidad.",
                "Res. 122/2018, Anexo I, art. 3");
        }
    }
}
