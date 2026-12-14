using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Cuenta;

[AllowAnonymous]
public sealed class AccesoContribuyenteModel(
    IHabilitacionesWebService habilitaciones,
    IContribuyenteOtpService otpService,
    INotificacionResolucionService notificacionService) : PageModel
{
    [BindProperty]
    public string DniCuit { get; set; } = string.Empty;

    [BindProperty]
    public string Codigo { get; set; } = string.Empty;

    public bool PasoCodigo { get; private set; }
    public string? CorreoEnmascarado { get; private set; }
    public string? ErrorMensaje { get; private set; }
    public string? InfoMensaje { get; private set; }

    public void OnGet()
    {
    }

    public IActionResult OnPostSolicitarCodigo()
    {
        var entrada = (DniCuit ?? string.Empty).Trim();
        var digitos = new string(entrada.Where(char.IsDigit).ToArray());
        if (digitos.Length < 7)
        {
            ErrorMensaje = "Ingresá tu DNI o CUIT/CUIL (sin espacios).";
            return Page();
        }

        var expedientes = habilitaciones.ListarPorTitularCuit(entrada);
        var primeroConCorreo = expedientes.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.CorreoElectronico));
        if (primeroConCorreo is null)
        {
            ErrorMensaje = "No encontramos una habilitación con correo registrado para ese DNI/CUIT. Consultá en la Dirección de Transporte de tu municipio.";
            return Page();
        }

        if (otpService.EstaEnCooldown(primeroConCorreo.CuitCuil))
        {
            PasoCodigo = true;
            DniCuit = primeroConCorreo.CuitCuil;
            CorreoEnmascarado = otpService.EnmascararCorreo(primeroConCorreo.CorreoElectronico);
            InfoMensaje = $"Ya te enviamos un código a {CorreoEnmascarado} hace menos de 1 minuto. Revisá tu correo o esperá unos segundos.";
            return Page();
        }

        var codigo = otpService.GenerarYGuardar(
            primeroConCorreo.CuitCuil,
            primeroConCorreo.TitularNombre,
            primeroConCorreo.Partido ?? "Lanús");

        var envio = notificacionService.EnviarCodigoAccesoContribuyente(
            primeroConCorreo.CorreoElectronico,
            primeroConCorreo.TitularNombre,
            codigo);

        if (!envio.EnviadoPorCorreo)
        {
            ErrorMensaje = $"No se pudo enviar el código al correo registrado ({otpService.EnmascararCorreo(primeroConCorreo.CorreoElectronico)}): {envio.Mensaje}";
            return Page();
        }

        PasoCodigo = true;
        DniCuit = primeroConCorreo.CuitCuil;
        CorreoEnmascarado = otpService.EnmascararCorreo(primeroConCorreo.CorreoElectronico);
        InfoMensaje = $"Te enviamos un código de 6 dígitos a {CorreoEnmascarado}. Revisá tu bandeja de entrada o spam.";
        return Page();
    }

    public async Task<IActionResult> OnPostVerificarCodigoAsync()
    {
        var entrada = (DniCuit ?? string.Empty).Trim();
        var (valido, registro, error) = otpService.ValidarYConsumir(entrada, Codigo);
        if (!valido || registro is null)
        {
            PasoCodigo = true;
            ErrorMensaje = error ?? "Código inválido.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, registro.TitularNombre),
            new(ClaimTypes.NameIdentifier, $"contrib-{registro.CuitDigitos}"),
            new(ClaimTypes.Role, RolesSistema.Contribuyente),
            new(ClaimsSistema.CuitCuil, registro.CuitOriginal),
            new(ClaimsSistema.Partido, registro.Partido)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        return RedirectToPage("/MiHabilitacion");
    }
}
