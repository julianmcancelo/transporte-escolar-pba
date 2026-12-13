using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Personas;

[Authorize]
public sealed class IndexModel : PageModel
{
    private readonly IPadronService _padron;

    public IndexModel(IPadronService padron)
    {
        _padron = padron;
    }

    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    [BindProperty(SupportsGet = true)]
    public RolPadron? RolFiltro { get; set; }

    public IReadOnlyList<PersonaPadronDto> Personas { get; private set; } = [];

    [BindProperty]
    public AltaPersonaInput Alta { get; set; } = new();

    [TempData]
    public string? MensajeExito { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public void OnGet()
    {
        Personas = _padron.ListarPersonas(RolFiltro, Busqueda);
    }

    public IActionResult OnPostCrear()
    {
        if (!User.IsInRole(RolesSistema.Administrador)) return Forbid();
        if (!ModelState.IsValid)
        {
            Personas = _padron.ListarPersonas(RolFiltro, Busqueda);
            return Page();
        }

        try
        {
            var creada = _padron.CrearPersona(new CrearPersonaPadronInput(
                Alta.PrimerNombre,
                Alta.SegundoNombre,
                Alta.Apellido,
                Alta.Dni,
                Alta.CuitCuil,
                Alta.TipoTitular,
                Alta.Rol,
                Alta.FechaNacimiento,
                Alta.DomicilioLegal,
                Alta.Localidad,
                Alta.Partido,
                Alta.CorreoElectronico,
                Alta.Telefono,
                Alta.LicenciaCategoria,
                Alta.VencimientoLicencia,
                Alta.LibretaSanitariaVigente,
                Alta.AntecedentesPenalesOk));

            MensajeExito = $"Persona '{creada.NombreCompleto}' registrada en el padrón.";
            return RedirectToPage();
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
            Personas = _padron.ListarPersonas(RolFiltro, Busqueda);
            return Page();
        }
    }

    public sealed class AltaPersonaInput
    {
        [Required(ErrorMessage = "Ingresá el primer nombre.")]
        public string PrimerNombre { get; set; } = string.Empty;
        public string? SegundoNombre { get; set; }

        [Required(ErrorMessage = "Ingresá el apellido o razón social.")]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el DNI.")]
        public string Dni { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el CUIT/CUIL.")]
        public string CuitCuil { get; set; } = string.Empty;

        public TipoTitular TipoTitular { get; set; } = TipoTitular.PersonaFisica;
        public RolPadron Rol { get; set; } = RolPadron.Titular;
        public DateOnly? FechaNacimiento { get; set; }

        [Required(ErrorMessage = "Ingresá el domicilio legal.")]
        public string DomicilioLegal { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá la localidad.")]
        public string Localidad { get; set; } = "Lanús";

        [Required(ErrorMessage = "Ingresá el partido.")]
        public string Partido { get; set; } = "Lanús";

        [Required(ErrorMessage = "Ingresá el correo electrónico."), EmailAddress]
        public string CorreoElectronico { get; set; } = string.Empty;

        public string? Telefono { get; set; }
        public string? LicenciaCategoria { get; set; }
        public DateOnly? VencimientoLicencia { get; set; }
        public bool LibretaSanitariaVigente { get; set; } = true;
        public bool AntecedentesPenalesOk { get; set; } = true;
    }
}
