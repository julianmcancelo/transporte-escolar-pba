using Org.BouncyCastle.X509;

namespace TransporteEscolar.Web.Security.FirmaDigital;

/// <summary>
/// Configuración de la validación de firma digital de resoluciones.
/// Variables de entorno:
///  - FIRMA_DIGITAL_EXIGIR=true: rechaza resoluciones sin firma digital válida.
///  - FIRMA_DIGITAL_FIRMANTES=20123456789,27123456780: CUIL de los funcionarios autorizados a firmar (opcional).
///  - FIRMA_DIGITAL_CADENA_DIR: carpeta con los certificados .crt/.cer/.pem de la AC Raíz y certificadores licenciados.
///  - FIRMA_DIGITAL_OCSP=false: desactiva la consulta de revocación en línea.
/// </summary>
public sealed class OpcionesFirmaDigital
{
    public bool ExigirFirma { get; init; }

    public bool ConsultarRevocacion { get; init; } = true;

    /// <summary>CUIL (solo dígitos) de quienes pueden firmar resoluciones. Vacío = cualquier firmante con certificado válido.</summary>
    public IReadOnlySet<string> FirmantesAutorizados { get; init; } = new HashSet<string>();

    /// <summary>Certificados autofirmados de la AC Raíz de la República Argentina (2007 y 2016).</summary>
    public IReadOnlyList<X509Certificate> RaicesConfiables { get; init; } = [];

    /// <summary>Certificados intermedios de certificadores licenciados (AC ONTI, AC Modernización-PFDR, etc.).</summary>
    public IReadOnlyList<X509Certificate> Intermedios { get; init; } = [];

    public static OpcionesFirmaDigital DesdeConfiguracion(IConfiguration configuracion, ILogger? logger = null)
    {
        var carpeta = configuracion["FIRMA_DIGITAL_CADENA_DIR"]?.Trim();
        if (string.IsNullOrWhiteSpace(carpeta))
            carpeta = Path.Combine(AppContext.BaseDirectory, "cadena-confianza");

        var (raices, intermedios) = CargarCertificados(carpeta, logger);

        var firmantes = (configuracion["FIRMA_DIGITAL_FIRMANTES"] ?? string.Empty)
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(SoloDigitos)
            .Where(c => c.Length == 11)
            .ToHashSet();

        return new OpcionesFirmaDigital
        {
            ExigirFirma = EsVerdadero(configuracion["FIRMA_DIGITAL_EXIGIR"], porDefecto: false),
            ConsultarRevocacion = EsVerdadero(configuracion["FIRMA_DIGITAL_OCSP"], porDefecto: true),
            FirmantesAutorizados = firmantes,
            RaicesConfiables = raices,
            Intermedios = intermedios
        };
    }

    public static (List<X509Certificate> Raices, List<X509Certificate> Intermedios) CargarCertificados(string carpeta, ILogger? logger = null)
    {
        var raices = new List<X509Certificate>();
        var intermedios = new List<X509Certificate>();
        if (!Directory.Exists(carpeta))
        {
            logger?.LogWarning("Firma digital: no existe la carpeta de cadena de confianza {Carpeta}.", carpeta);
            return (raices, intermedios);
        }

        var parser = new X509CertificateParser();
        foreach (var archivo in Directory.EnumerateFiles(carpeta)
                     .Where(f => f.EndsWith(".crt", StringComparison.OrdinalIgnoreCase)
                              || f.EndsWith(".cer", StringComparison.OrdinalIgnoreCase)
                              || f.EndsWith(".pem", StringComparison.OrdinalIgnoreCase))
                     .OrderBy(f => f, StringComparer.Ordinal))
        {
            try
            {
                foreach (var cert in parser.ReadCertificates(File.ReadAllBytes(archivo)))
                {
                    if (EsAutofirmado(cert)) raices.Add(cert);
                    else intermedios.Add(cert);
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Firma digital: no se pudo leer el certificado {Archivo}.", archivo);
            }
        }

        logger?.LogInformation("Firma digital: {Raices} raíces y {Intermedios} intermedios cargados desde {Carpeta}.",
            raices.Count, intermedios.Count, carpeta);
        return (raices, intermedios);
    }

    internal static bool EsAutofirmado(X509Certificate cert)
    {
        if (!cert.SubjectDN.Equivalent(cert.IssuerDN)) return false;
        try
        {
            cert.Verify(cert.GetPublicKey());
            return true;
        }
        catch
        {
            return false;
        }
    }

    internal static string SoloDigitos(string? valor) =>
        new((valor ?? string.Empty).Where(char.IsDigit).ToArray());

    private static bool EsVerdadero(string? valor, bool porDefecto) =>
        string.IsNullOrWhiteSpace(valor)
            ? porDefecto
            : valor.Trim().ToLowerInvariant() is "1" or "true" or "si" or "sí" or "yes";
}
