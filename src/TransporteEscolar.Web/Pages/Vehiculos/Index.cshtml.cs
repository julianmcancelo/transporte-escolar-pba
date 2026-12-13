using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Vehiculos;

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

    public IReadOnlyList<VehiculoPadronDto> Vehiculos { get; private set; } = [];

    [BindProperty]
    public AltaVehiculoInput Alta { get; set; } = new();

    [TempData]
    public string? MensajeExito { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public IActionResult OnGet()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronVer)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        Vehiculos = _padron.ListarVehiculos(Busqueda, partidoEfectivo);
        return Page();
    }

    public IActionResult OnPostCrear()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        if (!ModelState.IsValid)
        {
            Vehiculos = _padron.ListarVehiculos(Busqueda, partidoEfectivo);
            return Page();
        }

        try
        {
            _padron.CrearVehiculo(new CrearVehiculoPadronInput(
                Alta.Dominio,
                Alta.Marca,
                Alta.Modelo,
                Alta.AnioInscripcion,
                Alta.NumeroChasis,
                Alta.NumeroMotor,
                Alta.CapacidadAsientos,
                Alta.VencimientoVtv,
                Alta.CompaniaSeguro,
                Alta.NumeroPoliza,
                Alta.VencimientoPoliza,
                Alta.VencimientoDesinfeccion,
                null,
                Alta.EsRenovacionComunal,
                string.IsNullOrWhiteSpace(partidoEfectivo) ? "Lanús" : partidoEfectivo));

            MensajeExito = $"Vehículo '{Alta.Dominio.ToUpperInvariant()}' registrado en la flota.";
            return RedirectToPage();
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
            Vehiculos = _padron.ListarVehiculos(Busqueda, partidoEfectivo);
            return Page();
        }
    }

    public sealed class AltaVehiculoInput
    {
        [Required(ErrorMessage = "Ingresá el dominio.")]
        public string Dominio { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá la marca.")]
        public string Marca { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el modelo.")]
        public string Modelo { get; set; } = string.Empty;

        [Range(1950, 2100)]
        public int AnioInscripcion { get; set; } = DateTime.Today.Year - 3;

        public string? NumeroChasis { get; set; }
        public string? NumeroMotor { get; set; }

        [Range(1, 100)]
        public int CapacidadAsientos { get; set; } = 15;

        public DateOnly VencimientoVtv { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddMonths(6));
        public string? CompaniaSeguro { get; set; }
        public string? NumeroPoliza { get; set; }
        public DateOnly VencimientoPoliza { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddMonths(6));
        public DateOnly VencimientoDesinfeccion { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddMonths(3));
        public bool EsRenovacionComunal { get; set; }
    }
}
