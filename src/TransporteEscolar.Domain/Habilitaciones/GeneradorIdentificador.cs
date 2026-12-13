namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Generador de identificador de 7 dígitos (3 partido + 4 correlativos).
/// Fuente: Res. 122/2018, art. 10.
/// </summary>
public static class GeneradorIdentificador
{
    public static string Formatear(string codigoPartido, int correlativo)
    {
        if (string.IsNullOrWhiteSpace(codigoPartido) || codigoPartido.Length != 3 || !codigoPartido.All(char.IsDigit))
        {
            throw new ReglasDominioException(
                "PARTIDO_INVALIDO",
                "El código de partido debe tener exactamente 3 dígitos numéricos.",
                "Res. 122/2018, Anexo III, art. 2");
        }

        if (correlativo is < 1 or > 9999)
        {
            throw new ReglasDominioException(
                "CORRELATIVO_AGOTADO",
                "El correlativo debe estar entre 1 y 9999.",
                "Res. 122/2018, art. 10");
        }

        return $"{codigoPartido}{correlativo:D4}";
    }
}
