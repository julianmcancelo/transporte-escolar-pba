using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TransporteEscolar.Web.Persistence;

namespace TransporteEscolar.Web.Services;

public static class ClaimsSistema
{
    public const string Partido = "partido";

    public static string? ObtenerPartidoJurisdiccion(this ClaimsPrincipal? user)
    {
        var valor = user?.FindFirstValue(Partido)?.Trim();
        return string.IsNullOrWhiteSpace(valor) ? null : valor;
    }
}

public static class RolesSistema
{
    public const string Administrador = "Administrador";
    public const string Revisor = "Revisor";
    public const string Consulta = "Consulta";

    public static readonly string[] Todos = [Administrador, Revisor, Consulta];
}

public sealed class UsuarioSistema
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Rol { get; set; } = RolesSistema.Consulta;
    public string? Partido { get; set; }
    public bool Activo { get; set; } = true;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; init; } = DateTimeOffset.UtcNow;
}

public interface IUsuariosService
{
    UsuarioSistema? Autenticar(string email, string password);
    IReadOnlyList<UsuarioSistema> Listar();
    (bool Exito, string? Error, UsuarioSistema? Usuario) Crear(string nombre, string email, string rol, string password, string? partido = null);
    (bool Exito, string? Error) CambiarRol(Guid id, string nuevoRol);
    (bool Exito, string? Error) CambiarPartido(Guid id, string? partido);
    (bool Exito, string? Error) CambiarEstado(Guid id, bool activo);
}

public sealed class UsuariosService : IUsuariosService
{
    private const string PkUsuario = "USUARIO";
    private readonly ConcurrentDictionary<Guid, UsuarioSistema> _usuarios = new();
    private readonly PasswordHasher<UsuarioSistema> _hasher = new();
    private readonly ITransporteDynamoStore? _store;

    public UsuariosService() : this(null)
    {
    }

    public UsuariosService(ITransporteDynamoStore? store)
    {
        _store = store;
        if (_store is null)
        {
            foreach (var u in ConstruirIniciales())
            {
                _usuarios[u.Id] = u;
            }
        }
        else if (_store.IntentarMarcarSemilla("SEED_USUARIOS_V1"))
        {
            var iniciales = ConstruirIniciales();
            _store.GuardarEnLote(PkUsuario, iniciales.Select(u => (u.Id.ToString(), u)));
        }
    }

    private List<UsuarioSistema> ConstruirIniciales()
    {
        return
        [
            CrearUsuarioInicial("Administrador General", "admin@transporte.gba.gob.ar", RolesSistema.Administrador, "Admin2026!", null),
            CrearUsuarioInicial("Revisor Técnico", "revisor@transporte.gba.gob.ar", RolesSistema.Revisor, "Revisor2026!", "Lanús"),
            CrearUsuarioInicial("Operador Consulta", "consulta@transporte.gba.gob.ar", RolesSistema.Consulta, "Consulta2026!", "Lanús")
        ];
    }

    private UsuarioSistema CrearUsuarioInicial(string nombre, string email, string rol, string password, string? partido)
    {
        var usuario = new UsuarioSistema
        {
            Nombre = nombre,
            Email = email.Trim().ToLowerInvariant(),
            Rol = rol,
            Partido = NormalizarPartido(partido),
            Activo = true
        };
        usuario.PasswordHash = _hasher.HashPassword(usuario, password);
        return usuario;
    }

    private static string? NormalizarPartido(string? partido)
    {
        var limpio = partido?.Trim();
        return string.IsNullOrWhiteSpace(limpio) ? null : limpio;
    }

    public UsuarioSistema? Autenticar(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return null;

        var normalizado = email.Trim().ToLowerInvariant();
        var usuario = Listar().FirstOrDefault(u => u.Email == normalizado);
        if (usuario is null || !usuario.Activo)
            return null;

        var resultado = _hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password);
        if (resultado == PasswordVerificationResult.Failed)
            return null;

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = _hasher.HashPassword(usuario, password);
            if (_store is not null)
            {
                _store.Guardar(PkUsuario, usuario.Id.ToString(), usuario);
            }
        }

        return usuario;
    }

    public IReadOnlyList<UsuarioSistema> Listar()
    {
        IEnumerable<UsuarioSistema> origen = _store is not null
            ? _store.Listar<UsuarioSistema>(PkUsuario)
            : _usuarios.Values;

        return origen
            .OrderBy(u => u.CreadoEn)
            .ThenBy(u => u.Email, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public (bool Exito, string? Error, UsuarioSistema? Usuario) Crear(
        string nombre,
        string email,
        string rol,
        string password,
        string? partido = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return (false, "El nombre es obligatorio.", null);

        if (string.IsNullOrWhiteSpace(email))
            return (false, "El correo electrónico es obligatorio.", null);

        if (!RolesSistema.Todos.Contains(rol))
            return (false, "El rol seleccionado no es válido.", null);

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            return (false, "La contraseña debe tener al menos 8 caracteres.", null);

        var normalizado = email.Trim().ToLowerInvariant();
        if (Listar().Any(u => u.Email == normalizado))
            return (false, "Ya existe un usuario registrado con ese correo electrónico.", null);

        var usuario = new UsuarioSistema
        {
            Nombre = nombre.Trim(),
            Email = normalizado,
            Rol = rol,
            Partido = NormalizarPartido(partido),
            Activo = true
        };
        usuario.PasswordHash = _hasher.HashPassword(usuario, password);
        if (_store is not null)
        {
            _store.Guardar(PkUsuario, usuario.Id.ToString(), usuario);
        }
        else
        {
            _usuarios[usuario.Id] = usuario;
        }

        return (true, null, usuario);
    }

    public (bool Exito, string? Error) CambiarRol(Guid id, string nuevoRol)
    {
        if (!RolesSistema.Todos.Contains(nuevoRol))
            return (false, "El rol seleccionado no es válido.");

        var usuario = _store is not null
            ? _store.Obtener<UsuarioSistema>(PkUsuario, id.ToString())
            : (_usuarios.TryGetValue(id, out var u) ? u : null);

        if (usuario is null)
            return (false, "Usuario no encontrado.");

        usuario.Rol = nuevoRol;
        if (_store is not null)
        {
            _store.Guardar(PkUsuario, usuario.Id.ToString(), usuario);
        }

        return (true, null);
    }

    public (bool Exito, string? Error) CambiarPartido(Guid id, string? partido)
    {
        var usuario = _store is not null
            ? _store.Obtener<UsuarioSistema>(PkUsuario, id.ToString())
            : (_usuarios.TryGetValue(id, out var u) ? u : null);

        if (usuario is null)
            return (false, "Usuario no encontrado.");

        usuario.Partido = NormalizarPartido(partido);
        if (_store is not null)
        {
            _store.Guardar(PkUsuario, usuario.Id.ToString(), usuario);
        }

        return (true, null);
    }

    public (bool Exito, string? Error) CambiarEstado(Guid id, bool activo)
    {
        var usuario = _store is not null
            ? _store.Obtener<UsuarioSistema>(PkUsuario, id.ToString())
            : (_usuarios.TryGetValue(id, out var u) ? u : null);

        if (usuario is null)
            return (false, "Usuario no encontrado.");

        usuario.Activo = activo;
        if (_store is not null)
        {
            _store.Guardar(PkUsuario, usuario.Id.ToString(), usuario);
        }

        return (true, null);
    }
}
