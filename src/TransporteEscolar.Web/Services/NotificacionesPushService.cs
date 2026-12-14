using System.Collections.Concurrent;
using TransporteEscolar.Web.Persistence;

namespace TransporteEscolar.Web.Services;

public sealed record NotificacionPushDto(
    string Id,
    string Titulo,
    string Mensaje,
    string Tipo,
    string DestinatarioCuit, // "TODOS" o dígitos de DNI/CUIT
    string Partido,
    string EnviadaPor,
    DateTimeOffset FechaUtc);

public interface INotificacionesPushService
{
    NotificacionPushDto Enviar(string titulo, string mensaje, string tipo, string? destinatarioCuit, string? partido, string enviadaPor);
    IReadOnlyList<NotificacionPushDto> ListarTodas(string? partido = null);
    IReadOnlyList<NotificacionPushDto> ListarParaContribuyente(string? cuitCuil, string? partido = null);
}

public sealed class NotificacionesPushService(ITransporteDynamoStore? dynamoStore = null) : INotificacionesPushService
{
    private const string PkNotif = "NOTIF_PUSH";
    private readonly ConcurrentDictionary<string, NotificacionPushDto> _memoria = new(StringComparer.Ordinal);

    public NotificacionPushDto Enviar(
        string titulo,
        string mensaje,
        string tipo,
        string? destinatarioCuit,
        string? partido,
        string enviadaPor)
    {
        var id = $"{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..24];
        var digitos = SoloDigitos(destinatarioCuit);
        var destino = string.IsNullOrWhiteSpace(digitos) ? "TODOS" : digitos;
        var tipoNorm = string.IsNullOrWhiteSpace(tipo) ? "INFO" : tipo.Trim().ToUpperInvariant();
        var item = new NotificacionPushDto(
            id,
            titulo.Trim(),
            mensaje.Trim(),
            tipoNorm,
            destino,
            string.IsNullOrWhiteSpace(partido) ? "Todos" : partido.Trim(),
            string.IsNullOrWhiteSpace(enviadaPor) ? "Administrador" : enviadaPor.Trim(),
            DateTimeOffset.UtcNow);

        if (dynamoStore is not null)
        {
            dynamoStore.Guardar(PkNotif, $"ID#{id}", item);
        }
        else
        {
            _memoria[id] = item;
        }

        return item;
    }

    public IReadOnlyList<NotificacionPushDto> ListarTodas(string? partido = null)
    {
        var todas = ObtenerTodas();
        if (!string.IsNullOrWhiteSpace(partido))
        {
            todas = todas.Where(n =>
                string.Equals(n.Partido, "Todos", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(n.Partido, partido, StringComparison.OrdinalIgnoreCase));
        }

        return todas.OrderByDescending(n => n.FechaUtc).Take(100).ToList();
    }

    public IReadOnlyList<NotificacionPushDto> ListarParaContribuyente(string? cuitCuil, string? partido = null)
    {
        var cuitDigitos = SoloDigitos(cuitCuil);
        var todas = ObtenerTodas();
        return todas
            .Where(n => CoincideDestino(n.DestinatarioCuit, cuitDigitos) &&
                        (string.IsNullOrWhiteSpace(partido) ||
                         string.Equals(n.Partido, "Todos", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(n.Partido, partido, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(n => n.FechaUtc)
            .Take(50)
            .ToList();
    }

    private IEnumerable<NotificacionPushDto> ObtenerTodas()
    {
        if (dynamoStore is not null)
        {
            return dynamoStore.Listar<NotificacionPushDto>(PkNotif);
        }

        return _memoria.Values;
    }

    private static bool CoincideDestino(string destino, string cuitDigitos)
    {
        if (string.Equals(destino, "TODOS", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.IsNullOrEmpty(cuitDigitos))
        {
            return false;
        }

        if (destino == cuitDigitos)
        {
            return true;
        }

        // Permitir coincidencia DNI (7-8 dígitos) dentro de CUIT (11 dígitos)
        if (cuitDigitos.Length == 11 && destino.Length is 7 or 8)
        {
            return cuitDigitos.Substring(2, 8).TrimStart('0') == destino.TrimStart('0');
        }

        return false;
    }

    private static string SoloDigitos(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? string.Empty : new string(texto.Where(char.IsDigit).ToArray());
}
