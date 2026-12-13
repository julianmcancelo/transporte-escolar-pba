using System.Security.Cryptography;
using Amazon.S3;
using Amazon.S3.Model;

namespace TransporteEscolar.Web.Persistence;

public sealed record ResultadoGuardadoPdf(
    string Clave,
    string NombreArchivo,
    string HashSha256,
    long TamanoBytes);

public interface IAlmacenamientoResoluciones
{
    ResultadoGuardadoPdf GuardarPdf(string habilitacionId, string nombreArchivo, byte[] contenido);
    byte[]? ObtenerPdf(string clave);
}

public static class ValidadorPdfResolucion
{
    public const int MaxTamanoBytes = 10 * 1024 * 1024; // 10 MB

    public static string ValidarYCalcularSha256(byte[] contenido)
    {
        if (contenido is null || contenido.Length < 5)
            throw new InvalidOperationException("El archivo PDF está vacío o es inválido.");

        if (contenido.Length > MaxTamanoBytes)
            throw new InvalidOperationException("El PDF supera el tamaño máximo permitido de 10 MB.");

        // Bytes mágicos reales de PDF: %PDF-
        if (contenido[0] != 0x25 || contenido[1] != 0x50 || contenido[2] != 0x44 || contenido[3] != 0x46 || contenido[4] != 0x2D)
            throw new InvalidOperationException("El archivo cargado no es un documento PDF válido (%PDF-).");

        return Convert.ToHexString(SHA256.HashData(contenido)).ToLowerInvariant();
    }

    public static string SanitizarNombre(string? nombreArchivo)
    {
        var baseName = Path.GetFileName(string.IsNullOrWhiteSpace(nombreArchivo) ? "resolucion.pdf" : nombreArchivo.Trim());
        var limpio = new string(baseName.Where(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_').ToArray());
        if (string.IsNullOrWhiteSpace(limpio)) limpio = "resolucion.pdf";
        if (!limpio.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) limpio += ".pdf";
        return limpio;
    }
}

public sealed class S3AlmacenamientoResoluciones(IAmazonS3 s3Client, string bucketName) : IAlmacenamientoResoluciones
{
    public ResultadoGuardadoPdf GuardarPdf(string habilitacionId, string nombreArchivo, byte[] contenido)
    {
        var sha256 = ValidadorPdfResolucion.ValidarYCalcularSha256(contenido);
        var nombreLimpio = ValidadorPdfResolucion.SanitizarNombre(nombreArchivo);
        var clave = $"resoluciones/{habilitacionId}/{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{nombreLimpio}";

        using var ms = new MemoryStream(contenido);
        var req = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = clave,
            InputStream = ms,
            ContentType = "application/pdf",
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
        };
        s3Client.PutObjectAsync(req).GetAwaiter().GetResult();

        return new ResultadoGuardadoPdf(clave, nombreLimpio, sha256, contenido.Length);
    }

    public byte[]? ObtenerPdf(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) return null;
        try
        {
            using var resp = s3Client.GetObjectAsync(bucketName, clave).GetAwaiter().GetResult();
            using var ms = new MemoryStream();
            resp.ResponseStream.CopyTo(ms);
            return ms.ToArray();
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}

public sealed class LocalAlmacenamientoResoluciones(string carpetaBase) : IAlmacenamientoResoluciones
{
    public ResultadoGuardadoPdf GuardarPdf(string habilitacionId, string nombreArchivo, byte[] contenido)
    {
        var sha256 = ValidadorPdfResolucion.ValidarYCalcularSha256(contenido);
        var nombreLimpio = ValidadorPdfResolucion.SanitizarNombre(nombreArchivo);
        var clave = $"{habilitacionId}_{DateTimeOffset.UtcNow:yyyyMMddHHmmss}_{nombreLimpio}";

        Directory.CreateDirectory(carpetaBase);
        var ruta = Path.Combine(carpetaBase, clave);
        File.WriteAllBytes(ruta, contenido);

        return new ResultadoGuardadoPdf(clave, nombreLimpio, sha256, contenido.Length);
    }

    public byte[]? ObtenerPdf(string clave)
    {
        if (string.IsNullOrWhiteSpace(clave)) return null;
        var soloNombre = Path.GetFileName(clave);
        var ruta = Path.Combine(carpetaBase, soloNombre);
        return File.Exists(ruta) ? File.ReadAllBytes(ruta) : null;
    }
}
