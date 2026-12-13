namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Cálculo de vigencia de la habilitación.
/// Fuente: Res. 122/2018, art. 9.
/// </summary>
public static class ReglasVigencia
{
    /// <summary>
    /// Calcula la fecha de vencimiento.
    /// Supuesto pendiente de confirmación jurídica: si se otorga después del inicio del ciclo,
    /// se adopta otorgamiento + 1 año.
    /// </summary>
    public static DateOnly CalcularVencimiento(
        DateOnly fechaOtorgamiento,
        DateOnly cicloInicio,
        DateOnly cicloInicioSiguiente)
    {
        if (cicloInicio >= cicloInicioSiguiente)
        {
            throw new ReglasDominioException(
                "CICLO_INVALIDO",
                "La fecha de inicio del ciclo lectivo debe ser anterior al inicio del ciclo siguiente.",
                "Res. 122/2018, art. 9");
        }

        if (fechaOtorgamiento <= cicloInicio)
        {
            return cicloInicioSiguiente.AddDays(-1);
        }

        // Supuesto marcado: otorgamiento posterior al inicio del ciclo => +1 año.
        return fechaOtorgamiento.AddYears(1);
    }
}
