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
public sealed class ConfigurarInicialModel(IUsuariosService usuariosService) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? MensajeError { get; private set; }

    public IActionResult OnGet()
    {
        if (usuariosService.TieneUsuarios())
        {
            return RedirectToPage("/Cuenta/Ingresar");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (usuariosService.TieneUsuarios())
        {
            return RedirectToPage("/Cuenta/Ingresar");
        }

        if (!ModelState.IsValid)
        {
            MensajeError = "Revisá los datos para crear el Administrador General.";
            return Page();
        }

        if (!string.Equals(Input.Password, Input.ConfirmarPassword, StringComparison.Ordinal))
        {
            MensajeError = "Las contraseñas no coinciden.";
            return Page();
        }

        var (exito, error, usuario) = usuariosService.Crear(
            Input.Nombre,
            Input.Email,
            RolesSistema.SuperAdmin,
            Input.Password,
            partido: null,
            cuitCuil: null);

        if (!exito || usuario is null)
        {
            MensajeError = error ?? "No se pudo crear el usuario administrador.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.Nombre),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.Rol),
            new(ClaimsSistema.Partido, string.Empty),
            new(ClaimsSistema.PartidosPermitidos, string.Empty),
            new(ClaimsSistema.CuitCuil, string.Empty)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

        return RedirectToPage("/Cuenta/SeleccionarPartido");
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Ingresá tu nombre completo.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá un correo electrónico.")]
        [EmailAddress(ErrorMessage = "Correo electrónico inválido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá una contraseña.")]
        [MinLength(8, ErrorMessage = "Mínimo 8 caracteres.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirmá la contraseña.")]
        [DataType(DataType.Password)]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
}
