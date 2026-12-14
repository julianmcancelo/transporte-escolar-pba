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

    public IActionResult OnGetDescargarPlantillaCsv()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronVer)) return Forbid();

        var contenido = string.Join("\r\n",
        [
            "Dominio;Marca;Modelo;Año Inscripción Inicial;N° Chasis;N° Motor;Asientos;Vencimiento VTV(dd/MM/yyyy);Aseguradora;N° Póliza;Vencimiento Póliza(dd/MM/yyyy);Vencimiento Desinfección(dd/MM/yyyy);Renovación Comunal(SI/NO)",
            "AE512KD;Mercedes-Benz;Sprinter 515 CDI;2021;8AC906657ME123456;65195532145678;19;12/08/2027;Federación Patronal;POL-2026-00981;30/11/2026;30/06/2026;NO",
            "AB340MN;Renault;Master Minibus;2018;93YMAF4CEJJ987654;M9T706C012345;16;15/09/2026;La Caja;POL-2026-00412;31/12/2026;15/07/2026;SI"
        ]);
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(contenido)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "plantilla-padron-vehiculos.csv");
    }

    public IActionResult OnPostImportarMasivo(string? textoMasivo, IFormFile? archivoCsv)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        var partido = string.IsNullOrWhiteSpace(partidoEfectivo) ? "Lanús" : partidoEfectivo;

        if (archivoCsv is { Length: > 0 })
        {
            if (archivoCsv.Length > 2 * 1024 * 1024)
            {
                MensajeError = "El archivo CSV supera el máximo permitido (2 MB).";
                return RedirectToPage();
            }
            using var reader = new StreamReader(archivoCsv.OpenReadStream(), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var contenidoArchivo = reader.ReadToEnd();
            textoMasivo = string.IsNullOrWhiteSpace(textoMasivo)
                ? contenidoArchivo
                : textoMasivo + "\n" + contenidoArchivo;
        }

        if (string.IsNullOrWhiteSpace(textoMasivo))
        {
            MensajeError = "Subí un archivo CSV o pegá al menos una fila con datos de vehículos.";
            return RedirectToPage();
        }

        var lineas = textoMasivo
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var importados = 0;
        var omitidos = 0;

        foreach (var linea in lineas)
        {
            var sep = linea.Contains('\t') ? '\t' : (linea.Contains(';') ? ';' : ',');
            var cols = linea.Split(sep).Select(c => c.Trim()).ToArray();
            if (cols.Length < 4) { omitidos++; continue; }

            var dominio = cols[0].ToUpperInvariant().Replace(" ", "");
            if (string.IsNullOrWhiteSpace(dominio) || dominio.Equals("DOMINIO", StringComparison.OrdinalIgnoreCase))
            {
                omitidos++;
                continue;
            }

            var marca = cols[1];
            var modelo = cols[2];
            if (!int.TryParse(cols[3], out var anio) || anio < 1950 || anio > DateTime.Today.Year + 1)
            {
                omitidos++;
                continue;
            }

            var chasis = cols.Length > 4 && !string.IsNullOrWhiteSpace(cols[4]) ? cols[4].ToUpperInvariant() : null;
            var motor = cols.Length > 5 && !string.IsNullOrWhiteSpace(cols[5]) ? cols[5].ToUpperInvariant() : null;
            var asientos = cols.Length > 6 && int.TryParse(cols[6], out var a) && a is >= 1 and <= 100 ? a : 15;
            var vtoVtv = (cols.Length > 7 ? ParsearFechaOpcional(cols[7]) : null) ?? hoy.AddMonths(6);
            var aseguradora = cols.Length > 8 && !string.IsNullOrWhiteSpace(cols[8]) ? cols[8] : null;
            var poliza = cols.Length > 9 && !string.IsNullOrWhiteSpace(cols[9]) ? cols[9] : null;
            var vtoPoliza = (cols.Length > 10 ? ParsearFechaOpcional(cols[10]) : null) ?? hoy.AddMonths(6);
            var vtoDesinf = (cols.Length > 11 ? ParsearFechaOpcional(cols[11]) : null) ?? hoy.AddMonths(3);
            var esRenovacion = cols.Length > 12 && ParsearBoolSiNo(cols[12], false);

            try
            {
                _padron.CrearVehiculo(new CrearVehiculoPadronInput(
                    dominio,
                    marca,
                    modelo,
                    anio,
                    chasis,
                    motor,
                    asientos,
                    vtoVtv,
                    aseguradora,
                    poliza,
                    vtoPoliza,
                    vtoDesinf,
                    null,
                    esRenovacion,
                    partido));
                importados++;
            }
            catch
            {
                omitidos++;
            }
        }

        if (importados > 0)
            MensajeExito = $"Se importaron {importados} vehículo(s) a la flota." + (omitidos > 0 ? $" ({omitidos} fila(s) omitidas)." : "");
        else
            MensajeError = "No se pudo importar ningún vehículo. Descargá la plantilla de muestra para respetar las columnas.";

        return RedirectToPage();
    }

    private static DateOnly? ParsearFechaOpcional(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string[] formatos = ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy"];
        return DateOnly.TryParseExact(raw.Trim(), formatos, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)
            ? d
            : null;
    }

    private static bool ParsearBoolSiNo(string? raw, bool valorPorDefecto)
    {
        if (string.IsNullOrWhiteSpace(raw)) return valorPorDefecto;
        var v = raw.Trim().ToUpperInvariant();
        if (v is "NO" or "FALSE" or "0" or "N") return false;
        if (v is "SI" or "SÍ" or "TRUE" or "1" or "S") return true;
        return valorPorDefecto;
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
