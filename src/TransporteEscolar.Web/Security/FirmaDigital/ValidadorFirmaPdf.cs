using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Cms;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.X509;
using Attribute = Org.BouncyCastle.Asn1.Cms.Attribute;

namespace TransporteEscolar.Web.Security.FirmaDigital;

public interface IValidadorFirmaPdf
{
    ResultadoFirmaPdf Validar(byte[] pdf);

    DecisionCargaResolucion EvaluarParaCarga(byte[] pdf);
}

/// <summary>
/// Valida firmas digitales PAdES / PKCS#7 desacopladas dentro de un PDF, según la infraestructura
/// de firma digital de la República Argentina (Ley 25.506):
///  1. Integridad: el hash del contenido firmado (ByteRange) coincide y la firma cubre todo el archivo.
///  2. Cadena de confianza: el certificado del firmante llega a una AC Raíz configurada.
///  3. Revocación: consulta OCSP al certificador (solo si la cadena es confiable).
///  4. Fecha cierta: sello de tiempo RFC 3161, si viene incluido.
/// </summary>
public sealed partial class ValidadorFirmaPdf(OpcionesFirmaDigital opciones, IVerificadorRevocacion revocacion) : IValidadorFirmaPdf
{
    private const int MaxNivelesCadena = 8;

    [GeneratedRegex(@"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]", RegexOptions.CultureInvariant)]
    private static partial Regex RegexByteRange();

    public DecisionCargaResolucion EvaluarParaCarga(byte[] pdf)
    {
        var resultado = Validar(pdf);
        var principal = resultado.FirmaPrincipal;

        if (resultado.Estado is EstadoFirmaPdf.Invalida)
            return new(false, $"El PDF no se cargó: {resultado.Mensaje}", resultado);

        if (resultado.EsValida && principal?.FirmanteAutorizado == false)
            return new(!opciones.ExigirFirma,
                opciones.ExigirFirma
                    ? $"El PDF no se cargó: {principal.Firmante} no figura entre los funcionarios autorizados a firmar resoluciones."
                    : $"Atención: {principal.Firmante} no figura entre los funcionarios autorizados a firmar resoluciones.",
                resultado);

        if (resultado.EsValida)
            return new(true, $"Firma digital verificada: {DescribirFirmante(principal)}.", resultado);

        if (opciones.ExigirFirma)
            return new(false, $"El PDF no se cargó: {resultado.Mensaje} Se requiere la firma digital del funcionario.", resultado);

        return new(true, $"Atención: {resultado.Mensaje}", resultado);
    }

    public ResultadoFirmaPdf Validar(byte[] pdf)
    {
        var ahora = DateTimeOffset.UtcNow;
        var sha = pdf is null ? string.Empty : Convert.ToHexString(SHA256.HashData(pdf)).ToLowerInvariant();

        if (pdf is null || pdf.Length < 5 || Encoding.ASCII.GetString(pdf, 0, 5) != "%PDF-")
            return new(EstadoFirmaPdf.Error, "El archivo no es un PDF válido.", false, [], sha, ahora);

        List<RangoFirma> rangos;
        try
        {
            rangos = BuscarRangosFirma(pdf);
        }
        catch (Exception ex)
        {
            return new(EstadoFirmaPdf.Error, $"No se pudo leer la firma del PDF ({ex.Message}).", false, [], sha, ahora);
        }

        if (rangos.Count == 0)
            return new(EstadoFirmaPdf.SinFirma, "El PDF no tiene firma digital.", false, [], sha, ahora);

        var firmas = rangos.Select(r => ValidarFirma(pdf, r)).ToList();
        var ultima = firmas[^1];
        var integro = ultima.CubreTodoElDocumento && firmas.All(f => f.Estado != EstadoFirmaPdf.Invalida);

        EstadoFirmaPdf estado;
        string mensaje;
        var invalida = firmas.FirstOrDefault(f => f.Estado == EstadoFirmaPdf.Invalida);
        if (invalida is not null)
        {
            estado = EstadoFirmaPdf.Invalida;
            mensaje = invalida.Mensaje;
        }
        else if (!ultima.CubreTodoElDocumento)
        {
            estado = EstadoFirmaPdf.Invalida;
            mensaje = "El documento fue modificado después de firmarse.";
        }
        else if (firmas.Any(f => f.Estado == EstadoFirmaPdf.Error))
        {
            estado = EstadoFirmaPdf.Error;
            mensaje = firmas.First(f => f.Estado == EstadoFirmaPdf.Error).Mensaje;
        }
        else if (firmas.Any(f => f.Estado == EstadoFirmaPdf.NoConfiable))
        {
            estado = EstadoFirmaPdf.NoConfiable;
            mensaje = firmas.First(f => f.Estado == EstadoFirmaPdf.NoConfiable).Mensaje;
        }
        else if (firmas.Any(f => f.Estado == EstadoFirmaPdf.ValidaSinRevocacion))
        {
            estado = EstadoFirmaPdf.ValidaSinRevocacion;
            mensaje = "Firma válida. No se pudo consultar si el certificado fue revocado.";
        }
        else
        {
            estado = EstadoFirmaPdf.Valida;
            mensaje = firmas.Count == 1 ? "Firma digital válida." : $"Las {firmas.Count} firmas digitales son válidas.";
        }

        return new(estado, mensaje, integro, firmas, sha, ahora);
    }

    private FirmaPdfDetalle ValidarFirma(byte[] pdf, RangoFirma rango)
    {
        var cubreTodo = rango.Inicio2 + rango.Largo2 == pdf.Length;

        CmsSignedData cms;
        SignerInformation firmante;
        X509Certificate? certFirmante;
        try
        {
            var contenidoFirmado = new byte[rango.Largo1 + rango.Largo2];
            Buffer.BlockCopy(pdf, 0, contenidoFirmado, 0, rango.Largo1);
            Buffer.BlockCopy(pdf, rango.Inicio2, contenidoFirmado, rango.Largo1, rango.Largo2);

            cms = new CmsSignedData(new CmsProcessableByteArray(contenidoFirmado), rango.Pkcs7);
            var firmantes = cms.GetSignerInfos().GetSigners();
            if (firmantes.Count != 1)
                return Detalle(EstadoFirmaPdf.Error, "La firma tiene un formato no soportado.", cubreTodo);

            firmante = firmantes.First();
            certFirmante = cms.GetCertificates().EnumerateMatches(firmante.SignerID).FirstOrDefault();
            if (certFirmante is null)
                return Detalle(EstadoFirmaPdf.Error, "La firma no incluye el certificado del firmante.", cubreTodo);

            if (!firmante.Verify(certFirmante))
                return Detalle(EstadoFirmaPdf.Invalida, "La firma no corresponde al contenido: el documento fue alterado.", cubreTodo, certFirmante);
        }
        catch (CmsException ex) when (ex.Message.Contains("message-digest", StringComparison.OrdinalIgnoreCase)
                                      || ex.Message.Contains("digest", StringComparison.OrdinalIgnoreCase))
        {
            return Detalle(EstadoFirmaPdf.Invalida, "El documento fue alterado después de firmarse.", cubreTodo);
        }
        catch (Exception ex)
        {
            return Detalle(EstadoFirmaPdf.Error, $"No se pudo leer la firma ({ex.Message}).", cubreTodo);
        }

        if (!TieneUsoDeFirma(certFirmante))
            return Detalle(EstadoFirmaPdf.Invalida, "El certificado no está habilitado para firmar documentos.", cubreTodo, certFirmante);

        // Fecha: sello de tiempo (fecha cierta) o la declarada por el firmante.
        var sello = LeerSelloDeTiempo(firmante, cms);
        if (sello.Error is not null)
            return Detalle(EstadoFirmaPdf.Invalida, sello.Error, cubreTodo, certFirmante);

        var fechaDeclarada = LeerFechaDeclarada(firmante);
        var fechaFirma = sello.Fecha ?? fechaDeclarada;
        var fechaValidez = (fechaFirma ?? DateTimeOffset.UtcNow).UtcDateTime;

        if (!certFirmante.IsValid(fechaValidez))
            return Detalle(EstadoFirmaPdf.NoConfiable, "El certificado del firmante no estaba vigente a la fecha de verificación (resolución histórica).", cubreTodo, certFirmante, fechaFirma, sello.Fecha is not null);

        var pool = cms.GetCertificates().EnumerateMatches(null).Concat(opciones.Intermedios).ToList();
        var cadena = ConstruirCadena(certFirmante, pool, fechaValidez);
        if (cadena is null)
        {
            var mensaje = opciones.RaicesConfiables.Count == 0
                ? "No está configurada la cadena de confianza de la AC Raíz de la República Argentina."
                : "El certificado no fue emitido por un certificador licenciado reconocido.";
            return Detalle(EstadoFirmaPdf.NoConfiable, mensaje, cubreTodo, certFirmante, fechaFirma, sello.Fecha is not null);
        }

        // Revocación: solo con cadena confiable, así las URL OCSP vienen de un certificador licenciado.
        var consulta = opciones.ConsultarRevocacion && cadena.Count >= 2
            ? revocacion.Consultar(certFirmante, cadena[1])
            : new ConsultaRevocacion(EstadoRevocacion.NoVerificado, null, "Revocación no consultada.");

        if (consulta.Estado == EstadoRevocacion.Revocado)
        {
            var revocadoDespues = sello.Fecha is not null && consulta.FechaRevocacion is not null && consulta.FechaRevocacion > sello.Fecha;
            if (!revocadoDespues)
                return Detalle(EstadoFirmaPdf.Invalida, "El certificado del firmante está revocado.", cubreTodo, certFirmante, fechaFirma, sello.Fecha is not null, consulta.Estado);
        }

        var estado = consulta.Estado == EstadoRevocacion.NoVerificado ? EstadoFirmaPdf.ValidaSinRevocacion : EstadoFirmaPdf.Valida;
        var mensajeOk = estado == EstadoFirmaPdf.Valida ? "Firma digital válida." : "Firma válida; no se pudo consultar la revocación.";
        return Detalle(estado, mensajeOk, cubreTodo, certFirmante, fechaFirma, sello.Fecha is not null, consulta.Estado, cadena.Count >= 2 ? cadena[1] : null);
    }

    private FirmaPdfDetalle Detalle(
        EstadoFirmaPdf estado,
        string mensaje,
        bool cubreTodo,
        X509Certificate? cert = null,
        DateTimeOffset? fecha = null,
        bool porSello = false,
        EstadoRevocacion revocacionEstado = EstadoRevocacion.NoVerificado,
        X509Certificate? emisor = null)
    {
        var cuil = cert is null ? null : ObtenerCuil(cert);
        bool? autorizado = opciones.FirmantesAutorizados.Count == 0
            ? null
            : cuil is not null && opciones.FirmantesAutorizados.Contains(cuil);
        var certificador = emisor is not null
            ? Valor(emisor.SubjectDN, X509Name.CN)
            : cert is null ? null : Valor(cert.IssuerDN, X509Name.CN);

        return new FirmaPdfDetalle(
            estado,
            mensaje,
            cert is null ? "Desconocido" : (Valor(cert.SubjectDN, X509Name.CN) ?? cert.SubjectDN.ToString()),
            cuil,
            cert is null ? null : Valor(cert.SubjectDN, X509Name.T),
            cert is null ? null : Valor(cert.SubjectDN, X509Name.O),
            certificador,
            fecha,
            porSello,
            revocacionEstado,
            cubreTodo,
            autorizado);
    }

    private List<X509Certificate>? ConstruirCadena(X509Certificate hoja, List<X509Certificate> pool, DateTime fecha)
    {
        var cadena = new List<X509Certificate> { hoja };
        var actual = hoja;

        for (var nivel = 0; nivel < MaxNivelesCadena; nivel++)
        {
            if (opciones.RaicesConfiables.Any(r => r.Equals(actual)))
                return cadena;

            var siguiente = opciones.RaicesConfiables.Concat(pool)
                .Where(c => !c.Equals(actual) && c.SubjectDN.Equivalent(actual.IssuerDN))
                .FirstOrDefault(c => FirmaCon(actual, c) && c.IsValid(fecha) && c.GetBasicConstraints() >= 0);

            if (siguiente is null) return null;
            cadena.Add(siguiente);
            actual = siguiente;
        }

        return null;
    }

    private static bool FirmaCon(X509Certificate cert, X509Certificate emisor)
    {
        try
        {
            cert.Verify(emisor.GetPublicKey());
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TieneUsoDeFirma(X509Certificate cert)
    {
        var usos = cert.GetKeyUsage();
        // [0] digitalSignature, [1] nonRepudiation / contentCommitment
        return usos is null || usos[0] || usos[1];
    }

    private (DateTimeOffset? Fecha, string? Error) LeerSelloDeTiempo(SignerInformation firmante, CmsSignedData cms)
    {
        var atributo = firmante.UnsignedAttributes?[PkcsObjectIdentifiers.IdAASignatureTimeStampToken];
        if (atributo is null || atributo.AttrValues.Count == 0) return (null, null);

        try
        {
            var token = new TimeStampToken(new CmsSignedData(atributo.AttrValues[0].ToAsn1Object().GetEncoded()));
            var info = token.TimeStampInfo;

            var digest = DigestUtilities.CalculateDigest(info.MessageImprintAlgOid, firmante.GetSignature());
            if (!digest.AsSpan().SequenceEqual(info.GetMessageImprintDigest()))
                return (null, "El sello de tiempo no corresponde a esta firma.");

            var pool = token.GetCertificates().EnumerateMatches(null)
                .Concat(cms.GetCertificates().EnumerateMatches(null))
                .Concat(opciones.Intermedios)
                .ToList();

            var certTsa = pool.FirstOrDefault(c => EsCertificadoDelSello(c, token.SignerID));
            if (certTsa is null)
                return (null, "El sello de tiempo no incluye el certificado de la autoridad de sellado.");

            // Validate controla la firma del sello y que el certificado sea el que el sello declara (ESSCertID).
            token.Validate(certTsa);
            if (ConstruirCadena(certTsa, pool, info.GenTime) is null)
                return (null, "El sello de tiempo no fue emitido por una autoridad reconocida.");

            return (new DateTimeOffset(DateTime.SpecifyKind(info.GenTime, DateTimeKind.Utc)), null);
        }
        catch (TspValidationException)
        {
            return (null, "El sello de tiempo es inválido.");
        }
        catch (Exception ex)
        {
            return (null, $"No se pudo leer el sello de tiempo ({ex.Message}).");
        }
    }

    private static DateTimeOffset? LeerFechaDeclarada(SignerInformation firmante)
    {
        Attribute? atributo = firmante.SignedAttributes?[CmsAttributes.SigningTime];
        if (atributo is null || atributo.AttrValues.Count == 0) return null;
        try
        {
            var fecha = Org.BouncyCastle.Asn1.Cms.Time.GetInstance(atributo.AttrValues[0]).ToDateTime();
            return new DateTimeOffset(DateTime.SpecifyKind(fecha.ToUniversalTime(), DateTimeKind.Utc));
        }
        catch
        {
            return null;
        }
    }

    internal static string? ObtenerCuil(X509Certificate cert)
    {
        var serie = Valor(cert.SubjectDN, X509Name.SerialNumber);
        var digitos = OpcionesFirmaDigital.SoloDigitos(serie);
        return digitos.Length == 11 ? digitos : null;
    }

    private static string? Valor(X509Name? nombre, DerObjectIdentifier oid)
    {
        if (nombre is null) return null;
        var valores = nombre.GetValueList(oid);
        return valores.Count > 0 ? valores[0] : null;
    }

    private static string DescribirFirmante(FirmaPdfDetalle? firma)
    {
        if (firma is null) return "sin datos del firmante";
        var partes = new List<string> { firma.Firmante };
        if (!string.IsNullOrWhiteSpace(firma.Cargo)) partes.Add(firma.Cargo);
        if (firma.FechaFirma is { } f) partes.Add($"{f.ToOffset(TimeSpan.FromHours(-3)):dd/MM/yyyy HH:mm}");
        return string.Join(", ", partes);
    }

    // ----- Lectura de la estructura del PDF -----

    internal sealed record RangoFirma(int Largo1, int Inicio2, int Largo2, byte[] Pkcs7);

    internal static List<RangoFirma> BuscarRangosFirma(byte[] pdf)
    {
        var texto = Encoding.Latin1.GetString(pdf);
        var rangos = new List<RangoFirma>();
        var vistos = new HashSet<(long, long, long, long)>();

        foreach (Match m in RegexByteRange().Matches(texto))
        {
            var a = long.Parse(m.Groups[1].Value);
            var b = long.Parse(m.Groups[2].Value);
            var c = long.Parse(m.Groups[3].Value);
            var d = long.Parse(m.Groups[4].Value);
            if (!vistos.Add((a, b, c, d))) continue;

            if (a != 0 || b <= 0 || c <= b + 1 || d < 0 || c + d > pdf.Length)
                throw new InvalidDataException("ByteRange fuera de los límites del archivo");
            if (pdf[b] != (byte)'<' || pdf[c - 1] != (byte)'>')
                throw new InvalidDataException("ByteRange no apunta al contenido de la firma");

            var hex = texto.Substring((int)b + 1, (int)(c - b - 2));
            var bytes = DecodificarHex(hex);
            var pkcs7 = RecortarDer(bytes);
            rangos.Add(new RangoFirma((int)b, (int)c, (int)d, pkcs7));
        }

        return rangos.OrderBy(r => r.Inicio2 + r.Largo2).ToList();
    }

    private static byte[] DecodificarHex(string hex)
    {
        var limpio = new StringBuilder(hex.Length);
        foreach (var ch in hex)
            if (!char.IsWhiteSpace(ch)) limpio.Append(ch);
        if (limpio.Length % 2 == 1) limpio.Append('0');
        return Convert.FromHexString(limpio.ToString());
    }

    private static bool EsCertificadoDelSello(X509Certificate cert, SignerID id)
    {
        if (id.SerialNumber is not null && id.Issuer is not null)
            return cert.SerialNumber.Equals(id.SerialNumber) && cert.IssuerDN.Equivalent(id.Issuer);
        if (id.SubjectKeyIdentifier is { Length: > 0 } ski)
        {
            var ext = cert.GetExtensionValue(X509Extensions.SubjectKeyIdentifier);
            if (ext is null) return false;
            var propio = SubjectKeyIdentifier.GetInstance(Asn1Object.FromByteArray(ext.GetOctets())).GetKeyIdentifier();
            var buscado = Asn1OctetString.GetInstance(Asn1Object.FromByteArray(ski)).GetOctets();
            return propio.AsSpan().SequenceEqual(buscado);
        }
        return false;
    }

    /// <summary>El campo /Contents viene relleno con ceros: se recorta al largo real del DER.</summary>
    private static byte[] RecortarDer(byte[] datos)
    {
        if (datos.Length < 2 || datos[0] != 0x30)
            throw new InvalidDataException("la firma no es un objeto PKCS#7");

        int largo, cabecera;
        if ((datos[1] & 0x80) == 0)
        {
            largo = datos[1];
            cabecera = 2;
        }
        else
        {
            var bytesLargo = datos[1] & 0x7F;
            if (bytesLargo == 0)
            {
                // Largo indefinido (BER): se lee el primer objeto y se ignora el relleno.
                using var entrada = new Asn1InputStream(datos);
                var objeto = entrada.ReadObject() ?? throw new InvalidDataException("la firma está vacía");
                return objeto.GetEncoded();
            }
            if (bytesLargo > 4 || datos.Length < 2 + bytesLargo)
                throw new InvalidDataException("largo PKCS#7 inválido");
            largo = 0;
            for (var i = 0; i < bytesLargo; i++) largo = (largo << 8) | datos[2 + i];
            cabecera = 2 + bytesLargo;
        }

        var total = cabecera + largo;
        if (total > datos.Length || total <= 0)
            throw new InvalidDataException("largo PKCS#7 inválido");
        return datos[..total];
    }
}
