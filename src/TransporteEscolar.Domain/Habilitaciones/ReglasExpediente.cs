using System.Text.RegularExpressions;

namespace TransporteEscolar.Domain.Habilitaciones;

public static class ReglasExpediente
{
    private static readonly Regex FormatoExpedienteRegex = new(@"^[A-Z]\d{6}/\d{4}$", RegexOptions.Compiled);

    public static string Validar(string numeroExpediente, string? apellidoORazonSocial = null)
    {
        if (string.IsNullOrWhiteSpace(numeroExpediente))
        {
            throw new ReglasDominioException(
                "EXPEDIENTE_OBLIGATORIO",
                "El número de expediente es obligatorio.",
                "Res. 122/2018 - Mesa de Entradas");
        }

        var normalizado = numeroExpediente.Trim();
        if (!FormatoExpedienteRegex.IsMatch(normalizado))
        {
            throw new ReglasDominioException(
                "EXPEDIENTE_FORMATO_INVALIDO",
                "El número de expediente debe respetar el formato ^[A-Z]\\d{6}/\\d{4}$ (ej. G001234/2026).",
                "Res. 122/2018 - Mesa de Entradas");
        }

        var anio = int.Parse(normalizado.AsSpan(8, 4));
        if (anio < 1900 || anio > 2100)
        {
            throw new ReglasDominioException(
                "EXPEDIENTE_ANIO_INVALIDO",
                $"El año del expediente ({anio}) es inválido.",
                "Res. 122/2018 - Mesa de Entradas");
        }

        if (!string.IsNullOrWhiteSpace(apellidoORazonSocial))
        {
            var inicialApellido = char.ToUpperInvariant(apellidoORazonSocial.Trim()[0]);
            if (char.IsLetter(inicialApellido) && normalizado[0] != inicialApellido)
            {
                throw new ReglasDominioException(
                    "EXPEDIENTE_INICIAL_INVALIDA",
                    $"La letra inicial del expediente ('{normalizado[0]}') debe coincidir con la inicial del apellido o razón social ('{inicialApellido}').",
                    "Res. 122/2018 - Mesa de Entradas");
            }
        }

        return normalizado;
    }
}
