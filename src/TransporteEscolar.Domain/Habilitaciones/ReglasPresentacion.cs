namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Requisitos documentales y de flota para presentar el trámite.
/// Fuente: Res. 122/2018, Anexo I, art. 4, incisos a) a m).
/// </summary>
public static class ReglasPresentacion
{
    public static IReadOnlyList<TipoDocumento> ObtenerFaltantes(
        IEnumerable<TipoDocumento> documentosCargados)
    {
        var presentes = documentosCargados.ToHashSet();
        return Enum.GetValues<TipoDocumento>()
            .Where(req => !presentes.Contains(req))
            .ToArray();
    }

    public static void ValidarParaPresentar(
        IEnumerable<TipoDocumento> documentosCargados,
        int cantidadUnidades)
    {
        if (cantidadUnidades < 1)
        {
            throw new ReglasDominioException(
                "SIN_UNIDADES",
                "Debe registrar al menos una unidad para presentar el trámite.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        var faltantes = ObtenerFaltantes(documentosCargados);
        if (faltantes.Count > 0)
        {
            throw new ReglasDominioException(
                "DOCUMENTACION_INCOMPLETA",
                $"Faltan documentos obligatorios: {string.Join(", ", faltantes)}.",
                "Res. 122/2018, Anexo I, art. 4, incisos a) a m)");
        }
    }
}
