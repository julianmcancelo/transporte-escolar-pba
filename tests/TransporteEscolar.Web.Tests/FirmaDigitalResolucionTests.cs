#pragma warning disable CS0618 // APIs de Bouncy Castle marcadas obsoletas, usadas solo para armar datos de prueba.
using System.Text;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Cms;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.Utilities.Collections;
using Org.BouncyCastle.X509;
using TransporteEscolar.Web.Security.FirmaDigital;
using Attribute = Org.BouncyCastle.Asn1.Cms.Attribute;
using AttributeTable = Org.BouncyCastle.Asn1.Cms.AttributeTable;

namespace TransporteEscolar.Web.Tests;

public sealed class FirmaDigitalResolucionTests
{
    private const string CuilFuncionario = "20123456786";

    [Fact]
    public void FirmaValida_ConCadenaHastaLaRaiz_DevuelveValidaConDatosDelFirmante()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var validador = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente));

        var r = validador.Validar(pdf);

        Assert.True(r.Estado == EstadoFirmaPdf.Valida, r.Mensaje + " | " + string.Join(" / ", r.Firmas.Select(f => f.Mensaje)));
        Assert.True(r.DocumentoIntegro);
        var firma = Assert.Single(r.Firmas);
        Assert.Equal("CANCELO Julian Manuel", firma.Firmante);
        Assert.Equal("Director General de Movilidad y Transporte", firma.Cargo);
        Assert.Equal(CuilFuncionario, firma.Cuil);
        Assert.Equal("AC PRUEBA ONTI", firma.Certificador);
        Assert.False(firma.FechaPorSelloDeTiempo);
        Assert.NotNull(firma.FechaFirma);
    }

    [Fact]
    public void ContenidoAlteradoDespuesDeFirmar_DevuelveInvalida()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var idx = Encoding.Latin1.GetString(pdf).IndexOf("HABILITADA", StringComparison.Ordinal);
        pdf[idx] = (byte)'X';

        var r = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente)).Validar(pdf);

        Assert.Equal(EstadoFirmaPdf.Invalida, r.Estado);
        Assert.False(r.DocumentoIntegro);
    }

    [Fact]
    public void ContenidoAgregadoAlFinalDespuesDeFirmar_DevuelveInvalida()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var modificado = pdf.Concat(Encoding.Latin1.GetBytes("\n3 0 obj<</Agregado true>>endobj\n%%EOF\n")).ToArray();

        var r = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente)).Validar(modificado);

        Assert.Equal(EstadoFirmaPdf.Invalida, r.Estado);
        Assert.Contains("modificado", r.Mensaje);
    }

    [Fact]
    public void SinRaizConfigurada_DevuelveNoConfiable_YNoConsultaRevocacion()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var revocacion = new RevocacionFija(EstadoRevocacion.Vigente);
        var validador = new ValidadorFirmaPdf(new OpcionesFirmaDigital(), revocacion);

        var r = validador.Validar(pdf);

        Assert.Equal(EstadoFirmaPdf.NoConfiable, r.Estado);
        Assert.Equal(0, revocacion.Consultas);
    }

    [Fact]
    public void CertificadoDeOtraRaiz_DevuelveNoConfiable()
    {
        var pki = Pki.Instancia;
        var ajena = Pki.CrearRaiz("CN=AC RAIZ TRUCHA,C=AR");
        var (cert, clave) = Pki.CrearHoja(ajena.Cert, ajena.Clave, "CN=Impostor,SERIALNUMBER=CUIL 20111111112,C=AR");
        var pdf = PdfFirmado.Crear(cert, clave, [cert, ajena.Cert]);

        var r = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente)).Validar(pdf);

        Assert.Equal(EstadoFirmaPdf.NoConfiable, r.Estado);
    }

    [Fact]
    public void PdfSinFirma_SeAceptaConAviso_YSeRechazaSiSeExigeFirma()
    {
        var pki = Pki.Instancia;
        var pdf = Encoding.Latin1.GetBytes("%PDF-1.7\n1 0 obj<</Type/Catalog>>endobj\n%%EOF\n");

        var flexible = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente));
        var estricto = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente), exigir: true);

        Assert.Equal(EstadoFirmaPdf.SinFirma, flexible.Validar(pdf).Estado);
        var aviso = flexible.EvaluarParaCarga(pdf);
        Assert.True(aviso.Aceptada);
        Assert.StartsWith("Atención", aviso.Mensaje);
        Assert.False(estricto.EvaluarParaCarga(pdf).Aceptada);
    }

    [Fact]
    public void PdfAlterado_SeRechazaAunqueNoSeExijaFirma()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var idx = Encoding.Latin1.GetString(pdf).IndexOf("HABILITADA", StringComparison.Ordinal);
        pdf[idx] = (byte)'Y';

        var decision = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente)).EvaluarParaCarga(pdf);

        Assert.False(decision.Aceptada);
    }

    [Fact]
    public void CertificadoRevocado_SinSelloDeTiempo_DevuelveInvalida()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var revocacion = new RevocacionFija(EstadoRevocacion.Revocado, DateTimeOffset.UtcNow.AddDays(1));

        var r = CrearValidador(pki, revocacion).Validar(pdf);

        Assert.Equal(EstadoFirmaPdf.Invalida, r.Estado);
        Assert.Equal(1, revocacion.Consultas);
    }

    [Fact]
    public void ConSelloDeTiempo_UsaLaFechaCierta_YAceptaRevocacionPosterior()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia], conSello: true);
        var revocacion = new RevocacionFija(EstadoRevocacion.Revocado, DateTimeOffset.UtcNow.AddDays(30));

        var r = CrearValidador(pki, revocacion).Validar(pdf);

        Assert.True(r.Estado == EstadoFirmaPdf.Valida, r.Mensaje + " | " + string.Join(" / ", r.Firmas.Select(f => f.Mensaje)));
        var firma = Assert.Single(r.Firmas);
        Assert.True(firma.FechaPorSelloDeTiempo);
    }

    [Fact]
    public void RevocacionNoConsultable_DevuelveValidaSinRevocacion()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);

        var r = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.NoVerificado)).Validar(pdf);

        Assert.Equal(EstadoFirmaPdf.ValidaSinRevocacion, r.Estado);
        Assert.True(r.EsValida);
    }

    [Fact]
    public void FirmanteFueraDeLaListaDeAutorizados_SeRechazaSiSeExigeFirma()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var opciones = new OpcionesFirmaDigital
        {
            ExigirFirma = true,
            RaicesConfiables = [pki.Raiz],
            FirmantesAutorizados = new HashSet<string> { "27999999990" }
        };

        var decision = new ValidadorFirmaPdf(opciones, new RevocacionFija(EstadoRevocacion.Vigente)).EvaluarParaCarga(pdf);

        Assert.False(decision.Aceptada);
        Assert.Contains("no figura entre los funcionarios autorizados", decision.Mensaje);
    }

    [Fact]
    public void SinListaDeFirmantes_CualquierFirmaValidaDeLaCadenaOficialSeAcepta()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var validador = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente), exigir: true);

        var decision = validador.EvaluarParaCarga(pdf);

        Assert.True(decision.Aceptada);
        Assert.StartsWith("Firma digital verificada: CANCELO Julian Manuel", decision.Mensaje);
        Assert.Null(Assert.Single(decision.Resultado.Firmas).FirmanteAutorizado);
    }

    [Fact]
    public void FirmanteAutorizado_SeAcepta()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var opciones = new OpcionesFirmaDigital
        {
            ExigirFirma = true,
            RaicesConfiables = [pki.Raiz],
            FirmantesAutorizados = new HashSet<string> { CuilFuncionario }
        };

        var decision = new ValidadorFirmaPdf(opciones, new RevocacionFija(EstadoRevocacion.Vigente)).EvaluarParaCarga(pdf);

        Assert.True(decision.Aceptada);
        Assert.StartsWith("Firma digital verificada: CANCELO Julian Manuel", decision.Mensaje);
    }

    [Fact]
    public void RespuestaApi_NoExponeElCuil()
    {
        var pki = Pki.Instancia;
        var pdf = PdfFirmado.Crear(pki.Funcionario, pki.ClaveFuncionario, [pki.Funcionario, pki.Intermedia]);
        var r = CrearValidador(pki, new RevocacionFija(EstadoRevocacion.Vigente)).Validar(pdf);

        var json = System.Text.Json.JsonSerializer.Serialize(RespuestaFirmaResolucion.Desde(r));

        Assert.DoesNotContain(CuilFuncionario, json);
        Assert.Contains("\"EsValida\":true", json);
    }

    [Fact]
    public void CargaDeCertificadosDesdeCarpeta_SeparaRaicesDeIntermedios()
    {
        var pki = Pki.Instancia;
        var carpeta = Directory.CreateTempSubdirectory("cadena-").FullName;
        try
        {
            File.WriteAllBytes(Path.Combine(carpeta, "raiz.crt"), pki.Raiz.GetEncoded());
            File.WriteAllBytes(Path.Combine(carpeta, "intermedia.cer"), pki.Intermedia.GetEncoded());
            File.WriteAllText(Path.Combine(carpeta, "LEEME.md"), "no es un certificado");

            var (raices, intermedios) = OpcionesFirmaDigital.CargarCertificados(carpeta);

            Assert.Single(raices);
            Assert.Single(intermedios);
        }
        finally
        {
            Directory.Delete(carpeta, recursive: true);
        }
    }

    private static ValidadorFirmaPdf CrearValidador(Pki pki, IVerificadorRevocacion revocacion, bool exigir = false) =>
        new(new OpcionesFirmaDigital { ExigirFirma = exigir, RaicesConfiables = [pki.Raiz] }, revocacion);

    private sealed class RevocacionFija(EstadoRevocacion estado, DateTimeOffset? fecha = null) : IVerificadorRevocacion
    {
        public int Consultas { get; private set; }

        public ConsultaRevocacion Consultar(X509Certificate certificado, X509Certificate emisor)
        {
            Consultas++;
            return new ConsultaRevocacion(estado, fecha, "prueba");
        }
    }

    /// <summary>Infraestructura de prueba: raíz, certificador intermedio, funcionario y autoridad de sellado.</summary>
    private sealed class Pki
    {
        public static Pki Instancia { get; } = new();

        public X509Certificate Raiz { get; }
        public X509Certificate Intermedia { get; }
        public X509Certificate Funcionario { get; }
        public AsymmetricKeyParameter ClaveFuncionario { get; }
        public X509Certificate Tsa { get; }
        public AsymmetricKeyParameter ClaveTsa { get; }

        private Pki()
        {
            var raiz = CrearRaiz("CN=AC RAIZ PRUEBA,O=Prueba,C=AR");
            Raiz = raiz.Cert;

            var claveIntermedia = NuevaClave();
            Intermedia = Emitir(raiz.Cert.SubjectDN, raiz.Clave, new X509Name("CN=AC PRUEBA ONTI,O=Prueba,C=AR"), claveIntermedia.Public, esCa: true);

            (Funcionario, ClaveFuncionario) = CrearHoja(Intermedia, claveIntermedia.Private,
                $"CN=CANCELO Julian Manuel,T=Director General de Movilidad y Transporte,O=Municipio de Lanus,SERIALNUMBER=CUIL {CuilFuncionario},C=AR");

            var claveTsa = NuevaClave();
            Tsa = Emitir(Intermedia.SubjectDN, claveIntermedia.Private, new X509Name("CN=TSA PRUEBA,C=AR"), claveTsa.Public, esCa: false, esTsa: true);
            ClaveTsa = claveTsa.Private;
        }

        public static (X509Certificate Cert, AsymmetricKeyParameter Clave) CrearRaiz(string dn)
        {
            var clave = NuevaClave();
            var nombre = new X509Name(dn);
            return (Emitir(nombre, clave.Private, nombre, clave.Public, esCa: true), clave.Private);
        }

        public static (X509Certificate Cert, AsymmetricKeyParameter Clave) CrearHoja(X509Certificate emisor, AsymmetricKeyParameter claveEmisor, string dn)
        {
            var clave = NuevaClave();
            return (Emitir(emisor.SubjectDN, claveEmisor, new X509Name(dn), clave.Public, esCa: false), clave.Private);
        }

        private static AsymmetricCipherKeyPair NuevaClave()
        {
            var gen = new RsaKeyPairGenerator();
            gen.Init(new KeyGenerationParameters(new SecureRandom(), 2048));
            return gen.GenerateKeyPair();
        }

        private static X509Certificate Emitir(X509Name emisor, AsymmetricKeyParameter claveEmisor, X509Name sujeto, AsymmetricKeyParameter clavePublica, bool esCa, bool esTsa = false)
        {
            var gen = new X509V3CertificateGenerator();
            gen.SetSerialNumber(BigInteger.ProbablePrime(64, new SecureRandom()));
            gen.SetIssuerDN(emisor);
            gen.SetSubjectDN(sujeto);
            gen.SetNotBefore(DateTime.UtcNow.AddDays(-10));
            gen.SetNotAfter(DateTime.UtcNow.AddYears(2));
            gen.SetPublicKey(clavePublica);
            gen.AddExtension(X509Extensions.BasicConstraints, true, new BasicConstraints(esCa));
            gen.AddExtension(X509Extensions.KeyUsage, true, new KeyUsage(esCa
                ? KeyUsage.KeyCertSign | KeyUsage.CrlSign
                : KeyUsage.DigitalSignature | KeyUsage.NonRepudiation));
            if (esTsa)
                gen.AddExtension(X509Extensions.ExtendedKeyUsage, true, new ExtendedKeyUsage(KeyPurposeID.id_kp_timeStamping));
            return gen.Generate(new Asn1SignatureFactory("SHA256WITHRSA", claveEmisor));
        }
    }

    /// <summary>Arma un PDF mínimo con una firma PKCS#7 desacoplada, como la de Adobe o Firmar.gob.ar.</summary>
    private static class PdfFirmado
    {
        private const int LargoHexFirma = 16384;

        public static byte[] Crear(X509Certificate cert, AsymmetricKeyParameter clave, X509Certificate[] cadena, bool conSello = false)
        {
            var placeholderRango = "[0 0000000000 0000000000 0000000000]";
            var contenidoVacio = new string('0', LargoHexFirma);
            var texto =
                "%PDF-1.7\n" +
                "1 0 obj<</Type/Catalog/Resolucion (HABILITADA)>>endobj\n" +
                $"2 0 obj<</Type/Sig/Filter/Adobe.PPKLite/SubFilter/adbe.pkcs7.detached/ByteRange {placeholderRango}/Contents <{contenidoVacio}>>>endobj\n" +
                "%%EOF\n";

            var inicioContenido = texto.IndexOf("/Contents <", StringComparison.Ordinal) + "/Contents ".Length;
            var finContenido = inicioContenido + LargoHexFirma + 2;
            var rango = $"[0 {inicioContenido:D10} {finContenido:D10} {texto.Length - finContenido:D10}]";
            texto = texto.Replace(placeholderRango, rango);

            var pdf = Encoding.Latin1.GetBytes(texto);
            var firmado = pdf[..inicioContenido].Concat(pdf[finContenido..]).ToArray();

            var gen = new CmsSignedDataGenerator();
            gen.AddSignerInfoGenerator(new SignerInfoGeneratorBuilder().Build(new Asn1SignatureFactory("SHA256WITHRSA", clave), cert));
            gen.AddCertificates(CollectionUtilities.CreateStore(cadena));
            var cms = gen.Generate(new CmsProcessableByteArray(firmado), false);

            if (conSello) cms = AgregarSello(cms);

            var hex = Convert.ToHexString(cms.GetEncoded());
            var conFirma = texto.Replace("<" + contenidoVacio + ">", "<" + hex.PadRight(LargoHexFirma, '0') + ">");
            return Encoding.Latin1.GetBytes(conFirma);
        }

        private static CmsSignedData AgregarSello(CmsSignedData cms)
        {
            var pki = Pki.Instancia;
            var firmante = cms.GetSignerInfos().GetSigners().First();
            var hash = DigestUtilities.CalculateDigest("SHA256", firmante.GetSignature());

            var generadorPedido = new TimeStampRequestGenerator();
            generadorPedido.SetCertReq(true);
            var pedido = generadorPedido.Generate(TspAlgorithms.Sha256, hash, BigInteger.ValueOf(7));
            var tokenGen = new TimeStampTokenGenerator(pki.ClaveTsa, pki.Tsa, TspAlgorithms.Sha256, "1.2.3.4");
            tokenGen.SetCertificates(CollectionUtilities.CreateStore(new[] { pki.Tsa, pki.Intermedia }));
            var token = tokenGen.Generate(pedido, BigInteger.ValueOf(1), DateTime.UtcNow);

            var atributo = new Attribute(PkcsObjectIdentifiers.IdAASignatureTimeStampToken,
                new DerSet(Asn1Object.FromByteArray(token.GetEncoded())));
            var conSello = SignerInformation.ReplaceUnsignedAttributes(firmante, new AttributeTable(new Asn1EncodableVector(atributo)));
            return CmsSignedData.ReplaceSigners(cms, new SignerInformationStore(conSello));
        }
    }
}
