using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Persistence;

namespace TransporteEscolar.Web.Services;

public static class ClaimsSistema
{
    public const string Partido = "partido";
    public const string PartidosPermitidos = "partidos_permitidos";
    public const string CuitCuil = "cuit_cuil";

    public static string? ObtenerPartidoJurisdiccion(this ClaimsPrincipal? user)
    {
        var valor = user?.FindFirstValue(Partido)?.Trim();
        return string.IsNullOrWhiteSpace(valor) ? null : valor;
    }

    public static IReadOnlyList<string> ObtenerPartidosPermitidos(this ClaimsPrincipal? user)
    {
        var raw = user?.FindFirstValue(PartidosPermitidos);
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = user?.FindFirstValue(Partido);
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string? ObtenerCuitCuil(this ClaimsPrincipal? user)
    {
        var valor = user?.FindFirstValue(CuitCuil)?.Trim();
        return string.IsNullOrWhiteSpace(valor) ? null : valor;
    }
}

public static class RolesSistema
{
    public const string SuperAdmin = "SuperAdmin";
    public const string AdminPartido = "AdminPartido";
    public const string Administrador = "Administrador";
    public const string Revisor = "Revisor";
    public const string Operador = "Operador";
    public const string Consulta = "Consulta";
    public const string Contribuyente = "Contribuyente";

    public static readonly string[] Todos = [SuperAdmin, AdminPartido, Revisor, Operador, Consulta, Contribuyente];

    public static bool EsRolValido(string? rol) =>
        !string.IsNullOrWhiteSpace(rol) && (Todos.Contains(rol) || rol == Administrador);

    public static bool EsSuperAdmin(string? rol) =>
        rol is SuperAdmin or Administrador;
}

public sealed class UsuarioSistema
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Rol { get; set; } = RolesSistema.Consulta;
    public string? Partido { get; set; }
    public string? CuitCuil { get; set; }
    public bool Activo { get; set; } = true;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; init; } = DateTimeOffset.UtcNow;
}

public interface IUsuariosService
{
    bool TieneUsuarios();
    UsuarioSistema? Autenticar(string email, string password);
    IReadOnlyList<UsuarioSistema> Listar(string? partidoFiltro = null);
    (bool Exito, string? Error, UsuarioSistema? Usuario) Crear(string nombre, string email, string rol, string password, string? partido = null, string? cuitCuil = null);
    (bool Exito, string? Error) CambiarRol(Guid id, string nuevoRol);
    (bool Exito, string? Error) CambiarPartido(Guid id, string? partido);
    (bool Exito, string? Error) CambiarCuitCuil(Guid id, string? cuitCuil);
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
    }

    public bool TieneUsuarios() => Listar().Count > 0;

    private List<UsuarioSistema> ConstruirIniciales()
    {
        return
        [
            CrearUsuarioInicial("Administrador General", "admin@transporte.gba.gob.ar", RolesSistema.SuperAdmin, "Admin2026!", null),
            CrearUsuarioInicial("Revisor Técnico", "revisor@transporte.gba.gob.ar", RolesSistema.Revisor, "Revisor2026!", "Lanús"),
            CrearUsuarioInicial("Operador Consulta", "consulta@transporte.gba.gob.ar", RolesSistema.Consulta, "Consulta2026!", "Lanús")
        ];
    }

    private UsuarioSistema CrearUsuarioInicial(string nombre, string email, string rol, string password, string? partido, string? cuitCuil = null)
    {
        var usuario = new UsuarioSistema
        {
            Nombre = nombre,
            Email = email.Trim().ToLowerInvariant(),
            Rol = rol,
            Partido = NormalizarPartido(partido),
            CuitCuil = NormalizarCuitCuil(cuitCuil),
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

    private static string? NormalizarCuitCuil(string? cuitCuil)
    {
        var limpio = cuitCuil?.Trim();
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

    public IReadOnlyList<UsuarioSistema> Listar(string? partidoFiltro = null)
    {
        IEnumerable<UsuarioSistema> origen = _store is not null
            ? _store.Listar<UsuarioSistema>(PkUsuario)
            : _usuarios.Values;

        if (!string.IsNullOrWhiteSpace(partidoFiltro))
        {
            var normFiltro = DetalleExpedienteUi.NormalizarTextoBusqueda(partidoFiltro);
            origen = origen.Where(u =>
            {
                var normUsuario = DetalleExpedienteUi.NormalizarTextoBusqueda(u.Partido);
                return !string.IsNullOrEmpty(normUsuario) && normUsuario == normFiltro;
            });
        }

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
        string? partido = null,
        string? cuitCuil = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return (false, "El nombre es obligatorio.", null);

        if (string.IsNullOrWhiteSpace(email))
            return (false, "El correo electrónico es obligatorio.", null);

        if (!RolesSistema.EsRolValido(rol))
            return (false, "El rol seleccionado no es válido.", null);

        if (rol == RolesSistema.Contribuyente && string.IsNullOrWhiteSpace(cuitCuil))
            return (false, "El CUIT/CUIL o DNI es obligatorio para cuentas de Contribuyente.", null);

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
            CuitCuil = NormalizarCuitCuil(cuitCuil),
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
        if (!RolesSistema.EsRolValido(nuevoRol))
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

    public (bool Exito, string? Error) CambiarCuitCuil(Guid id, string? cuitCuil)
    {
        var usuario = _store is not null
            ? _store.Obtener<UsuarioSistema>(PkUsuario, id.ToString())
            : (_usuarios.TryGetValue(id, out var u) ? u : null);

        if (usuario is null)
            return (false, "Usuario no encontrado.");

        usuario.CuitCuil = NormalizarCuitCuil(cuitCuil);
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
