using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TransporteEscolar.Web.Pages.Cuenta;

[AllowAnonymous]
public sealed class SalirModel : PageModel
{
    public IActionResult OnGet()
    {
        return RedirectToPage("/Cuenta/Ingresar");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Cuenta/Ingresar");
    }
}
