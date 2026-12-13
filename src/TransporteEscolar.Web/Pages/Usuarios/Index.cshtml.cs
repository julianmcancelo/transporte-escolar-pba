using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Usuarios;

[Authorize(Roles = RolesSistema.Administrador)]
public sealed class IndexModel : PageModel
{
    private readonly IUsuariosService _usuariosService;

    public IndexModel(IUsuariosService usuariosService)
    {
        _usuariosService = usuariosService;
    }

    public IReadOnlyList<UsuarioSistema> Usuarios { get; private set; } = [];
    public string? MensajeExito { get; private set; }
    public string? MensajeError { get; private set; }

    [BindProperty]
    public NuevoUsuarioInput NuevoUsuario { get; set; } = new();

    public void OnGet()
    {
        CargarUsuarios();
    }

    public IActionResult OnPostCrear()
    {
        if (!ModelState.IsValid)
        {
            MensajeError = "Revisá los datos del nuevo usuario.";
            CargarUsuarios();
            return ResponderTablaSiHtmx();
        }

        var (exito, error, _) = _usuariosService.Crear(
            NuevoUsuario.Nombre,
            NuevoUsuario.Email,
            NuevoUsuario.Rol,
            NuevoUsuario.Password,
            NuevoUsuario.Partido);

        if (exito)
        {
            MensajeExito = $"Usuario {NuevoUsuario.Email.Trim().ToLowerInvariant()} creado correctamente.";
            NuevoUsuario = new NuevoUsuarioInput();
            ModelState.Clear();
        }
        else
        {
            MensajeError = error;
        }

        CargarUsuarios();
        return ResponderTablaSiHtmx();
    }

    public IActionResult OnPostCambiarRol(Guid id, string rol)
    {
        var (exito, error) = _usuariosService.CambiarRol(id, rol);
        if (exito)
            MensajeExito = "Rol actualizado correctamente.";
        else
            MensajeError = error;

        CargarUsuarios();
        return ResponderTablaSiHtmx();
    }

    public IActionResult OnPostCambiarPartido(Guid id, string? partido)
    {
        var (exito, error) = _usuariosService.CambiarPartido(id, partido);
        if (exito)
            MensajeExito = string.IsNullOrWhiteSpace(partido)
                ? "Jurisdicción actualizada a Todos los partidos (Provincia)."
                : $"Jurisdicción actualizada a {partido.Trim()}.";
        else
            MensajeError = error;

        CargarUsuarios();
        return ResponderTablaSiHtmx();
    }

    public IActionResult OnPostCambiarEstado(Guid id, bool activo)
    {
        var (exito, error) = _usuariosService.CambiarEstado(id, activo);
        if (exito)
            MensajeExito = activo ? "Usuario activado." : "Usuario desactivado.";
        else
            MensajeError = error;

        CargarUsuarios();
        return ResponderTablaSiHtmx();
    }

    private void CargarUsuarios()
    {
        Usuarios = _usuariosService.Listar();
    }

    private IActionResult ResponderTablaSiHtmx()
    {
        if (Request.Headers.ContainsKey("HX-Request"))
        {
            return Partial("_TablaUsuarios", this);
        }
        return Page();
    }

    public sealed class NuevoUsuarioInput
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Correo electrónico inválido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es obligatorio.")]
        public string Rol { get; set; } = RolesSistema.Consulta;

        public string? Partido { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MinLength(8, ErrorMessage = "Mínimo 8 caracteres.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
