using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using TransporteEscolar.Web.Persistence;

namespace TransporteEscolar.Web.Services;

public sealed record OtpRegistro(
    string CuitDigitos,
    string HashCodigo,
    DateTimeOffset ExpiraUtc,
    int Intentos,
    string TitularNombre,
    string CuitOriginal,
    string Partido);

public interface IContribuyenteOtpService
{
    bool EstaEnCooldown(string cuitOriginal);
    string GenerarYGuardar(string cuitOriginal, string titularNombre, string partido);
    (bool Valido, OtpRegistro? Registro, string? Error) ValidarYConsumir(string cuitOriginal, string codigoIngresado);
    string EnmascararCorreo(string correo);
}

public sealed class ContribuyenteOtpService(ITransporteDynamoStore? dynamoStore = null) : IContribuyenteOtpService
{
    private const string PkOtp = "OTP";
    private const int MaxIntentos = 5;
    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan CooldownReenvio = TimeSpan.FromSeconds(60);

    private readonly ConcurrentDictionary<string, OtpRegistro> _memoria = new(StringComparer.Ordinal);

    public bool EstaEnCooldown(string cuitOriginal)
    {
        var digitos = SoloDigitos(cuitOriginal);
        if (string.IsNullOrWhiteSpace(digitos)) return false;
        var existente = Obtener(digitos);
        if (existente is null || existente.ExpiraUtc <= DateTimeOffset.UtcNow) return false;
        var creadoUtc = existente.ExpiraUtc - Vigencia;
        return DateTimeOffset.UtcNow - creadoUtc < CooldownReenvio;
    }

    public string GenerarYGuardar(string cuitOriginal, string titularNombre, string partido)
    {
        var digitos = SoloDigitos(cuitOriginal);
        var codigo = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var registro = new OtpRegistro(
            digitos,
            HashSha256($"{digitos}:{codigo}"),
            DateTimeOffset.UtcNow.Add(Vigencia),
            0,
            titularNombre,
            cuitOriginal,
            partido);

        if (dynamoStore is not null)
        {
            dynamoStore.Guardar(PkOtp, $"CUIT#{digitos}", registro);
        }
        else
        {
            _memoria[digitos] = registro;
        }

        return codigo;
    }

    public (bool Valido, OtpRegistro? Registro, string? Error) ValidarYConsumir(string cuitOriginal, string codigoIngresado)
    {
        var digitos = SoloDigitos(cuitOriginal);
        var codigo = SoloDigitos(codigoIngresado);
        if (string.IsNullOrWhiteSpace(digitos) || codigo.Length != 6)
        {
            return (false, null, "Ingresá el código de 6 dígitos que recibiste por correo.");
        }

        var registro = Obtener(digitos);
        if (registro is null)
        {
            return (false, null, "No hay un código activo para ese DNI/CUIT. Solicitá uno nuevo.");
        }

        if (DateTimeOffset.UtcNow > registro.ExpiraUtc)
        {
            Eliminar(digitos);
            return (false, null, "El código venció (dura 10 minutos). Solicitá uno nuevo.");
        }

        if (registro.Intentos >= MaxIntentos)
        {
            Eliminar(digitos);
            return (false, null, "Superaste el máximo de intentos. Solicitá un nuevo código.");
        }

        var hashEsperado = HashSha256($"{digitos}:{codigo}");
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(hashEsperado),
                Encoding.UTF8.GetBytes(registro.HashCodigo)))
        {
            var actualizado = registro with { Intentos = registro.Intentos + 1 };
            Guardar(digitos, actualizado);
            return (false, null, "El código ingresado no es correcto. Revisá tu correo e intentá nuevamente.");
        }

        Eliminar(digitos);
        return (true, registro, null);
    }

    public string EnmascararCorreo(string correo)
    {
        var partes = correo.Trim().Split('@');
        if (partes.Length != 2) return "***";
        var usuario = partes[0];
        var visible = usuario.Length <= 2 ? usuario[..1] : usuario[..2];
        return $"{visible}***@{partes[1]}";
    }

    private OtpRegistro? Obtener(string digitos)
    {
        if (dynamoStore is not null)
        {
            return dynamoStore.Obtener<OtpRegistro>(PkOtp, $"CUIT#{digitos}");
        }
        return _memoria.TryGetValue(digitos, out var reg) ? reg : null;
    }

    private void Guardar(string digitos, OtpRegistro registro)
    {
        if (dynamoStore is not null)
        {
            dynamoStore.Guardar(PkOtp, $"CUIT#{digitos}", registro);
        }
        else
        {
            _memoria[digitos] = registro;
        }
    }

    private void Eliminar(string digitos)
    {
        if (dynamoStore is not null)
        {
            var vacio = new OtpRegistro(digitos, string.Empty, DateTimeOffset.MinValue, MaxIntentos, string.Empty, string.Empty, string.Empty);
            dynamoStore.Guardar(PkOtp, $"CUIT#{digitos}", vacio);
        }
        else
        {
            _memoria.TryRemove(digitos, out _);
        }
    }

    private static string SoloDigitos(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? string.Empty : new string(valor.Where(char.IsDigit).ToArray());

    private static string HashSha256(string texto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
}
