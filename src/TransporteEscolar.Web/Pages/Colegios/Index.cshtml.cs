using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Colegios;

[Authorize]
public sealed class IndexModel : PageModel
{
    private readonly IPadronService _padron;
    private readonly IHttpClientFactory _httpClientFactory;

    public IndexModel(IPadronService padron, IHttpClientFactory httpClientFactory)
    {
        _padron = padron;
        _httpClientFactory = httpClientFactory;
    }

    public static readonly string[] PartidosGeorefRapidos =
    [
        "Lanús", "Avellaneda", "Lomas de Zamora", "Quilmes", "La Plata",
        "Almirante Brown", "Berazategui", "Esteban Echeverría", "Ezeiza",
        "Florencio Varela", "La Matanza", "Morón", "San Isidro", "San Martín",
        "Tigre", "Tres de Febrero", "Vicente López"
    ];

    public IReadOnlyList<ColegioPadronDto> Colegios { get; private set; } = [];
    public int CantidadInicial { get; private set; }
    public int CantidadPrimario { get; private set; }
    public int CantidadSecundario { get; private set; }
    public int CantidadEspecial { get; private set; }
    public bool MostrarFormularioNuevo { get; private set; }
    public bool EsSuperAdmin { get; private set; }
    public bool PuedeEditar { get; private set; }
    public string? PartidoActivoTexto { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? PartidoFiltro { get; set; }

    [BindProperty]
    public List<string> PartidosImportar { get; set; } = [];

    [BindProperty]
    public string? PartidoExtraImportar { get; set; }

    [BindProperty]
    public bool ImportarTodos { get; set; }

    [BindProperty]
    public AltaColegioInput Alta { get; set; } = new();

    [TempData]
    public string? MensajeExito { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public IActionResult OnGet()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronVer)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        if (!string.IsNullOrWhiteSpace(partidoEfectivo))
        {
            Alta.Partido = partidoEfectivo;
        }
        CargarColegios();
        return Page();
    }

    public IActionResult OnPostCrear()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        if (!string.IsNullOrWhiteSpace(partidoEfectivo))
        {
            Alta.Partido = partidoEfectivo;
            ModelState.Remove("Alta.Partido");
        }

        if (!ModelState.IsValid)
        {
            MostrarFormularioNuevo = true;
            CargarColegios();
            return Page();
        }

        try
        {
            var creado = _padron.CrearColegio(new CrearColegioPadronInput(
                Alta.Cue, Alta.Nombre, Alta.Nivel, Alta.Direccion,
                Alta.Localidad, string.IsNullOrWhiteSpace(partidoEfectivo) ? Alta.Partido : partidoEfectivo,
                Alta.Telefono, Alta.Latitud, Alta.Longitud,
                Alta.Gestion, Alta.Turno));

            MensajeExito = $"Establecimiento '{creado.Nombre}' geolocalizado y registrado.";
            return RedirectToPage();
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
            MostrarFormularioNuevo = true;
            CargarColegios();
            return Page();
        }
    }

    public async Task<IActionResult> OnPostImportarLanusAsync(CancellationToken ct)
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (!ctx.EsSuperAdmin) return Forbid();

        var objetivos = new List<string>();
        if (ImportarTodos)
        {
            objetivos.AddRange(PartidosGeorefRapidos);
        }
        else
        {
            if (PartidosImportar is { Count: > 0 })
            {
                objetivos.AddRange(PartidosImportar.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(PartidoExtraImportar))
            {
                objetivos.Add(PartidoExtraImportar.Trim());
            }
            if (objetivos.Count == 0)
            {
                var activo = ServicioAutorizacion.ObtenerPartidoEfectivo(User, PartidoFiltro);
                objetivos.Add(string.IsNullOrWhiteSpace(activo) ? "Lanús" : activo);
            }
        }

        objetivos = objetivos.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        try
        {
            var cliente = _httpClientFactory.CreateClient();
            cliente.Timeout = TimeSpan.FromSeconds(25);
            var existentes = _padron.ListarColegios().Select(c => c.Cue).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var nuevosTotales = new List<CrearColegioPadronInput>();

            foreach (var partido in objetivos)
            {
                var url = $"https://apis.datos.gob.ar/georef/api/v2.0/establecimientos-educativos?provincia=Buenos%20Aires&departamento={Uri.EscapeDataString(partido)}&max=500";
                using var resp = await cliente.GetAsync(url, ct);
                if (!resp.IsSuccessStatusCode) continue;

                using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                if (!doc.RootElement.TryGetProperty("establecimientos_educativos", out var lista)) continue;

                foreach (var item in lista.EnumerateArray())
                {
                    var cue = item.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
                    var nombre = item.TryGetProperty("nombre", out var nomEl) ? nomEl.GetString() ?? "Sin nombre" : "Sin nombre";
                    if (string.IsNullOrWhiteSpace(cue) || existentes.Contains(cue)) continue;

                    double lat = -34.7061, lon = -58.3915;
                    if (item.TryGetProperty("centroide", out var cen))
                    {
                        if (cen.TryGetProperty("lat", out var latEl) && latEl.ValueKind == JsonValueKind.Number) lat = latEl.GetDouble();
                        if (cen.TryGetProperty("lon", out var lonEl) && lonEl.ValueKind == JsonValueKind.Number) lon = lonEl.GetDouble();
                    }

                    var direccion = item.TryGetProperty("domicilio", out var domEl) ? domEl.GetString() ?? partido : partido;
                    if (string.IsNullOrWhiteSpace(direccion)) direccion = partido;

                    var localidad = item.TryGetProperty("localidad", out var locEl) && locEl.TryGetProperty("nombre", out var locNom)
                        ? locNom.GetString() ?? partido
                        : partido;
                    if (string.IsNullOrWhiteSpace(localidad)) localidad = partido;

                    var nivel = InferirNivel(nombre);
                    var gestion = InferirGestion(nombre);
                    nuevosTotales.Add(new CrearColegioPadronInput(
                        cue, nombre, nivel, direccion, localidad, partido, null, lat, lon, gestion));
                    existentes.Add(cue);
                }
            }

            var importados = _padron.CrearColegiosEnLote(nuevosTotales);
            var resumenPartidos = objetivos.Count == 1 ? objetivos[0] : $"{objetivos.Count} partidos";
            MensajeExito = $"Se importaron {importados} establecimientos reales de {resumenPartidos} desde API Georef.";
        }
        catch (Exception ex)
        {
            MensajeError = $"No se pudo conectar con API Georef: {ex.Message}";
        }

        return RedirectToPage(new { PartidoFiltro });
    }

    private void CargarColegios()
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        EsSuperAdmin = ctx.EsSuperAdmin;
        PuedeEditar = ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar);

        var filtro = ctx.EsSuperAdmin && string.Equals(PartidoFiltro, "__TODOS__", StringComparison.Ordinal)
            ? null
            : ServicioAutorizacion.ObtenerPartidoEfectivo(User, PartidoFiltro);

        PartidoActivoTexto = string.IsNullOrWhiteSpace(filtro) ? "Provincia de Buenos Aires" : filtro;
        Colegios = _padron.ListarColegios(partido: filtro);
        CantidadInicial = Colegios.Count(c => c.Nivel.Contains("Inicial", StringComparison.OrdinalIgnoreCase));
        CantidadPrimario = Colegios.Count(c => c.Nivel.Contains("Primario", StringComparison.OrdinalIgnoreCase));
        CantidadSecundario = Colegios.Count(c => c.Nivel.Contains("Secundario", StringComparison.OrdinalIgnoreCase));
        CantidadEspecial = Colegios.Count(c => c.Nivel.Contains("Especial", StringComparison.OrdinalIgnoreCase));
    }

    private static string InferirNivel(string nombre)
    {
        var n = nombre.ToUpperInvariant();
        if (n.Contains("JARDIN") || n.Contains("JARDÍN") || n.Contains("MATERNAL") || n.Contains("INICIAL")) return "Inicial";
        if (n.Contains("ESPECIAL") || n.Contains("C.E.E.") || n.Contains("501") || n.Contains("502")) return "Especial";
        if (n.Contains("SECUNDARIA") || n.Contains("TECNICA") || n.Contains("TÉCNICA") || n.Contains("MEDIA") || n.Contains("POLIMODAL")) return "Secundario";
        return "Primario";
    }

    private static string InferirGestion(string nombre)
    {
        var n = nombre.ToUpperInvariant();
        if (n.Contains("MUNICIPAL")) return "Municipal";
        if (n.Contains("INSTITUTO") || n.Contains("COLEGIO") || n.Contains("PRIVAD")
            || n.Contains("SAN ") || n.Contains("SANTA ") || n.Contains("NTRA") || n.Contains("NUESTRA"))
            return "Privada";
        return "Estatal";
    }

    public sealed class AltaColegioInput
    {
        [Required(ErrorMessage = "Ingresá el CUE.")]
        public string Cue { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el nombre del establecimiento.")]
        public string Nombre { get; set; } = string.Empty;

        public string Nivel { get; set; } = "Primario";
        public string Gestion { get; set; } = "Estatal";
        public string? Turno { get; set; }

        [Required(ErrorMessage = "Ingresá la dirección.")]
        public string Direccion { get; set; } = string.Empty;

        public string Localidad { get; set; } = "Lanús Oeste";
        public string Partido { get; set; } = "Lanús";
        public string? Telefono { get; set; }

        [ModelBinder(BinderType = typeof(CoordenadaModelBinder))]
        [Range(-90, 90, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
        public double Latitud { get; set; } = -34.7061;

        [ModelBinder(BinderType = typeof(CoordenadaModelBinder))]
        [Range(-180, 180, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
        public double Longitud { get; set; } = -58.3915;
    }

    public sealed class CoordenadaModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valueProviderResult == ValueProviderResult.None)
                return Task.CompletedTask;

            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);
            var raw = valueProviderResult.FirstValue?.Trim();
            if (string.IsNullOrEmpty(raw))
                return Task.CompletedTask;

            var normalizado = raw.Replace(',', '.');
            if (double.TryParse(normalizado, NumberStyles.Float, CultureInfo.InvariantCulture, out var valor))
            {
                bindingContext.Result = ModelBindingResult.Success(valor);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    "Ingresá una coordenada numérica válida.");
            }

            return Task.CompletedTask;
        }
    }
}
