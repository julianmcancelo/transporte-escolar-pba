using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Cuenta;

[AllowAnonymous]
public sealed class IngresarModel : PageModel
{
    private const int MaxIntentosFallidos = 5;
    private static readonly TimeSpan VentanaBloqueo = TimeSpan.FromMinutes(2);

    private static readonly ConcurrentDictionary<string, (int Intentos, DateTimeOffset? BloqueadoHasta)> _intentosPorClave = new();

    private readonly IUsuariosService _usuariosService;

    public IngresarModel(IUsuariosService usuariosService)
    {
        _usuariosService = usuariosService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? MensajeError { get; private set; }

    public IActionResult OnGet()
    {
        if (!_usuariosService.TieneUsuarios())
        {
            return RedirectToPage("/Cuenta/ConfigurarInicial");
        }

        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_usuariosService.TieneUsuarios())
        {
            return RedirectToPage("/Cuenta/ConfigurarInicial");
        }
        if (!ModelState.IsValid)
        {
            MensajeError = "Por favor, completá tu correo electrónico y contraseña.";
            return Page();
        }

        var claveRateLimit = ObtenerClaveRateLimit(Input.Email);
        if (EstaBloqueado(claveRateLimit, out var segundosRestantes))
        {
            MensajeError = $"Demasiados intentos fallidos. Esperá {segundosRestantes} segundos antes de volver a intentar.";
            return Page();
        }

        var usuario = _usuariosService.Autenticar(Input.Email, Input.Password);
        if (usuario is null)
        {
            RegistrarIntentoFallido(claveRateLimit);
            MensajeError = "Credenciales inválidas o usuario inactivo. Verificá tu correo y contraseña.";
            return Page();
        }

        _intentosPorClave.TryRemove(claveRateLimit, out _);

        var primerPartido = (usuario.Partido ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault() ?? string.Empty;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.Nombre),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.Rol),
            new(ClaimsSistema.Partido, primerPartido),
            new(ClaimsSistema.PartidosPermitidos, usuario.Partido ?? string.Empty),
            new(ClaimsSistema.CuitCuil, usuario.CuitCuil ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = Input.Recordarme,
            AllowRefresh = true,
            ExpiresUtc = Input.Recordarme
                ? DateTimeOffset.UtcNow.AddDays(7)
                : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            authProperties);

        if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
        {
            return LocalRedirect(ReturnUrl);
        }

        if (string.Equals(usuario.Rol, RolesSistema.Contribuyente, StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToPage("/MiHabilitacion");
        }

        return RedirectToPage("/Cuenta/SeleccionarPartido");
    }

    private string ObtenerClaveRateLimit(string email)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
        return $"{ip}:{email.Trim().ToLowerInvariant()}";
    }

    private static bool EstaBloqueado(string clave, out int segundosRestantes)
    {
        segundosRestantes = 0;
        if (!_intentosPorClave.TryGetValue(clave, out var estado) || estado.BloqueadoHasta is null)
            return false;

        var restante = estado.BloqueadoHasta.Value - DateTimeOffset.UtcNow;
        if (restante <= TimeSpan.Zero)
        {
            _intentosPorClave.TryRemove(clave, out _);
            return false;
        }

        segundosRestantes = (int)Math.Ceiling(restante.TotalSeconds);
        return true;
    }

    private static void RegistrarIntentoFallido(string clave)
    {
        _intentosPorClave.AddOrUpdate(
            clave,
            _ => (1, null),
            (_, actual) =>
            {
                var nuevosIntentos = actual.Intentos + 1;
                DateTimeOffset? bloqueo = nuevosIntentos >= MaxIntentosFallidos
                    ? DateTimeOffset.UtcNow.Add(VentanaBloqueo)
                    : null;
                return (nuevosIntentos, bloqueo);
            });
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "Ingresá un correo electrónico válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool Recordarme { get; set; }
    }
}
