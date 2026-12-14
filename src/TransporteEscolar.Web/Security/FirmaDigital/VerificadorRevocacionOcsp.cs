using System.Net.Http.Headers;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Extension;

namespace TransporteEscolar.Web.Security.FirmaDigital;

public interface IVerificadorRevocacion
{
    ConsultaRevocacion Consultar(X509Certificate certificado, X509Certificate emisor);
}

/// <summary>No consulta revocación (para entornos sin salida a internet).</summary>
public sealed class VerificadorRevocacionDesactivado : IVerificadorRevocacion
{
    public ConsultaRevocacion Consultar(X509Certificate certificado, X509Certificate emisor) =>
        new(EstadoRevocacion.NoVerificado, null, "La consulta de revocación está desactivada.");
}

/// <summary>
/// Consulta el estado del certificado por OCSP, usando la URL que publica el propio certificado
/// (extensión Authority Information Access). AC ONTI publica http://pki.jgm.gob.ar/ocsp.
/// </summary>
public sealed class VerificadorRevocacionOcsp(HttpClient http, ILogger<VerificadorRevocacionOcsp>? logger = null) : IVerificadorRevocacion
{
    private static readonly DerObjectIdentifier IdKpOcspSigning = new("1.3.6.1.5.5.7.3.9");

    public ConsultaRevocacion Consultar(X509Certificate certificado, X509Certificate emisor)
    {
        var urls = ObtenerUrlsOcsp(certificado);
        if (urls.Count == 0)
            return new(EstadoRevocacion.NoVerificado, null, "El certificado no publica un servicio OCSP.");

        foreach (var url in urls)
        {
            try
            {
                var resultado = ConsultarUrl(url, certificado, emisor);
                if (resultado.Estado != EstadoRevocacion.NoVerificado) return resultado;
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Firma digital: falló la consulta OCSP a {Url}.", url);
            }
        }

        return new(EstadoRevocacion.NoVerificado, null, "No se pudo consultar el estado del certificado.");
    }

    private ConsultaRevocacion ConsultarUrl(string url, X509Certificate certificado, X509Certificate emisor)
    {
        var id = new CertificateID(new AlgorithmIdentifier(Org.BouncyCastle.Asn1.Oiw.OiwObjectIdentifiers.IdSha1, DerNull.Instance), emisor, certificado.SerialNumber);
        var generador = new OcspReqGenerator();
        generador.AddRequest(id);
        var pedido = generador.Generate().GetEncoded();

        using var contenido = new ByteArrayContent(pedido);
        contenido.Headers.ContentType = new MediaTypeHeaderValue("application/ocsp-request");
        using var respuestaHttp = http.PostAsync(url, contenido).GetAwaiter().GetResult();
        if (!respuestaHttp.IsSuccessStatusCode)
            return new(EstadoRevocacion.NoVerificado, null, $"El servicio OCSP respondió HTTP {(int)respuestaHttp.StatusCode}.");

        var cuerpo = respuestaHttp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
        var respuesta = new OcspResp(cuerpo);
        if (respuesta.Status != OcspRespStatus.Successful)
            return new(EstadoRevocacion.NoVerificado, null, $"El servicio OCSP devolvió el estado {respuesta.Status}.");

        if (respuesta.GetResponseObject() is not BasicOcspResp basica)
            return new(EstadoRevocacion.NoVerificado, null, "Respuesta OCSP sin contenido.");

        if (!RespuestaFirmadaPorQuienCorresponde(basica, emisor))
            return new(EstadoRevocacion.NoVerificado, null, "La respuesta OCSP no está firmada por el certificador.");

        foreach (var simple in basica.Responses)
        {
            if (!simple.GetCertID().MatchesIssuer(emisor) || !simple.GetCertID().SerialNumber.Equals(certificado.SerialNumber))
                continue;

            var estado = simple.GetCertStatus();
            if (estado is null)
                return new(EstadoRevocacion.Vigente, null, "Certificado vigente según OCSP.");
            if (estado is RevokedStatus revocado)
                return new(EstadoRevocacion.Revocado, new DateTimeOffset(DateTime.SpecifyKind(revocado.RevocationTime, DateTimeKind.Utc)), "Certificado revocado según OCSP.");
            return new(EstadoRevocacion.NoVerificado, null, "El certificador no conoce el certificado.");
        }

        return new(EstadoRevocacion.NoVerificado, null, "La respuesta OCSP no incluye el certificado consultado.");
    }

    private static bool RespuestaFirmadaPorQuienCorresponde(BasicOcspResp basica, X509Certificate emisor)
    {
        try
        {
            if (basica.Verify(emisor.GetPublicKey())) return true;
        }
        catch
        {
            // sigue con el certificado delegado
        }

        foreach (var delegado in basica.GetCerts() ?? [])
        {
            try
            {
                delegado.Verify(emisor.GetPublicKey());
                var usos = delegado.GetExtendedKeyUsage();
                if (usos is null || !usos.Contains(IdKpOcspSigning)) continue;
                if (basica.Verify(delegado.GetPublicKey())) return true;
            }
            catch
            {
                // no es un firmante OCSP válido
            }
        }

        return false;
    }

    internal static List<string> ObtenerUrlsOcsp(X509Certificate certificado)
    {
        var urls = new List<string>();
        var valor = certificado.GetExtensionValue(X509Extensions.AuthorityInfoAccess);
        if (valor is null) return urls;

        var aia = AuthorityInformationAccess.GetInstance(X509ExtensionUtilities.FromExtensionValue(valor));
        foreach (var descripcion in aia.GetAccessDescriptions())
        {
            if (!descripcion.AccessMethod.Equals(AccessDescription.IdADOcsp)) continue;
            var nombre = descripcion.AccessLocation;
            if (nombre.TagNo != GeneralName.UniformResourceIdentifier) continue;
            var url = DerIA5String.GetInstance(nombre.Name).GetString();
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                urls.Add(url);
        }

        return urls;
    }
}
