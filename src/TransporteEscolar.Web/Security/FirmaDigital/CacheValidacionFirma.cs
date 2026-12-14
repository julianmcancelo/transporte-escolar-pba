using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace TransporteEscolar.Web.Security.FirmaDigital;

/// <summary>
/// Guarda por unos minutos el resultado de validar un PDF, para no repetir la consulta OCSP
/// cada vez que la app abre la misma resolución.
/// </summary>
public sealed class CacheValidacionFirma(IValidadorFirmaPdf validador, TimeProvider? reloj = null)
{
    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(15);
    private const int MaxEntradas = 500;
    private readonly ConcurrentDictionary<string, ResultadoFirmaPdf> _cache = new();
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public ResultadoFirmaPdf Validar(byte[] pdf)
    {
        var sha = Convert.ToHexString(SHA256.HashData(pdf)).ToLowerInvariant();
        var ahora = _reloj.GetUtcNow();

        if (_cache.TryGetValue(sha, out var guardado) && ahora - guardado.ValidadoEnUtc < Vigencia)
            return guardado;

        var resultado = validador.Validar(pdf);
        if (_cache.Count >= MaxEntradas) _cache.Clear();
        _cache[sha] = resultado;
        return resultado;
    }
}
