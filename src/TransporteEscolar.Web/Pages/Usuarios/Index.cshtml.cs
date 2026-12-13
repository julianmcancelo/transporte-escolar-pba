using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Usuarios;

[Authorize(Roles = $"{RolesSistema.SuperAdmin},{RolesSistema.Administrador},{RolesSistema.AdminPartido}")]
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

    public bool EsSuperAdmin => ServicioAutorizacion.ObtenerContexto(User).EsSuperAdmin;
    public string? PartidoRestringido => EsSuperAdmin ? null : ServicioAutorizacion.ObtenerContexto(User).Partido;
    public string[] RolesPermitidos => EsSuperAdmin
        ? RolesSistema.Todos
        : RolesSistema.Todos.Where(r => r != RolesSistema.SuperAdmin).ToArray();

    [BindProperty]
    public NuevoUsuarioInput NuevoUsuario { get; set; } = new();

    public void OnGet()
    {
        if (!EsSuperAdmin)
        {
            NuevoUsuario.Partido = PartidoRestringido;
        }
        CargarUsuarios();
    }

    public IActionResult OnPostCrear()
    {
        var partidoObjetivo = EsSuperAdmin ? NuevoUsuario.Partido : PartidoRestringido;
        if (!ServicioAutorizacion.PuedeGestionarUsuario(User, NuevoUsuario.Rol, partidoObjetivo))
        {
            return Forbid();
        }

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
            partidoObjetivo,
            NuevoUsuario.CuitCuil);

        if (exito)
        {
            MensajeExito = $"Usuario {NuevoUsuario.Email.Trim().ToLowerInvariant()} creado correctamente.";
            NuevoUsuario = new NuevoUsuarioInput
            {
                Partido = EsSuperAdmin ? null : PartidoRestringido
            };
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
        var objetivo = ObtenerUsuarioObjetivo(id);
        if (objetivo is not null &&
            (!ServicioAutorizacion.PuedeGestionarUsuario(User, objetivo.Rol, objetivo.Partido) ||
             !ServicioAutorizacion.PuedeGestionarUsuario(User, rol, objetivo.Partido)))
        {
            return Forbid();
        }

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
        var objetivo = ObtenerUsuarioObjetivo(id);
        if (objetivo is not null &&
            (!ServicioAutorizacion.PuedeGestionarUsuario(User, objetivo.Rol, objetivo.Partido) ||
             !ServicioAutorizacion.PuedeGestionarUsuario(User, objetivo.Rol, partido)))
        {
            return Forbid();
        }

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
        var objetivo = ObtenerUsuarioObjetivo(id);
        if (objetivo is not null &&
            !ServicioAutorizacion.PuedeGestionarUsuario(User, objetivo.Rol, objetivo.Partido))
        {
            return Forbid();
        }

        var (exito, error) = _usuariosService.CambiarEstado(id, activo);
        if (exito)
            MensajeExito = activo ? "Usuario activado." : "Usuario desactivado.";
        else
            MensajeError = error;

        CargarUsuarios();
        return ResponderTablaSiHtmx();
    }

    private UsuarioSistema? ObtenerUsuarioObjetivo(Guid id) =>
        _usuariosService.Listar().FirstOrDefault(u => u.Id == id);

    private void CargarUsuarios()
    {
        Usuarios = _usuariosService.Listar(PartidoRestringido);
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

        public string? CuitCuil { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MinLength(8, ErrorMessage = "Mínimo 8 caracteres.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
