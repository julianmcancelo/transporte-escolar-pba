using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

public sealed class IndexModel(IHabilitacionesWebService servicio) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    [BindProperty(SupportsGet = true)]
    public EstadoHabilitacion? Estado { get; set; }

    [BindProperty(SupportsGet = true)]
    public TipoTramite? Tipo { get; set; }

    [BindProperty(SupportsGet = true)]
    public AlcanceServicio? Alcance { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Partido { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Orden { get; set; } = "exp";

    [BindProperty(SupportsGet = true)]
    public string? Dir { get; set; } = "asc";

    public IReadOnlyList<HabilitacionResumenDto> Habilitaciones { get; private set; } = [];
    public int TotalGeneral { get; private set; }
    public int CuentaPresentadas { get; private set; }
    public int CuentaEnRevision { get; private set; }
    public int CuentaHabilitadas { get; private set; }
    public int CuentaSuspendidas { get; private set; }

    public bool HayFiltros =>
        !string.IsNullOrWhiteSpace(Busqueda)
        || Estado.HasValue
        || Tipo.HasValue
        || Alcance.HasValue;

    private string? ResolverPartidoEfectivo() =>
        User.ObtenerPartidoJurisdiccion() ?? (string.IsNullOrWhiteSpace(Partido) ? null : Partido.Trim());

    public void OnGet()
    {
        CargarDatos();
    }

    public PartialViewResult OnGetFiltrar()
    {
        CargarDatos();
        return Partial("_TablaHabilitaciones", this);
    }

    public IActionResult OnGetExportarCsv()
    {
        CargarDatos();
        var sb = new StringBuilder();
        sb.AppendLine("Expediente;Tipo;Titular;CUIT;Alcance;Unidades;Estado;Vigencia");
        foreach (var h in Habilitaciones)
        {
            var vigencia = h.VencimientoHabilitacion?.ToString("dd/MM/yyyy") ?? string.Empty;
            sb.AppendLine($"{EscaparCsv(h.NumeroExpediente)};{h.TipoTramite};{EscaparCsv(h.TitularNombre)};{EscaparCsv(h.CuitCuil)};{h.Alcance};{h.CantidadUnidades};{h.Estado};{vigencia}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"habilitaciones-{DateTime.Today:yyyyMMdd}.csv");
    }

    private void CargarDatos()
    {
        var partido = ResolverPartidoEfectivo();
        var todas = servicio.Listar(null, null, partido);
        TotalGeneral = todas.Count;
        CuentaPresentadas = todas.Count(h => h.Estado == EstadoHabilitacion.PRESENTADA);
        CuentaEnRevision = todas.Count(h => h.Estado is EstadoHabilitacion.EN_REVISION or EstadoHabilitacion.OBSERVADA or EstadoHabilitacion.DICTAMEN_FAVORABLE);
        CuentaHabilitadas = todas.Count(h => h.Estado == EstadoHabilitacion.HABILITADA);
        CuentaSuspendidas = todas.Count(h => h.Estado == EstadoHabilitacion.SUSPENDIDA);

        IEnumerable<HabilitacionResumenDto> filtradas = servicio.Listar(Estado, Busqueda, partido);

        if (Tipo.HasValue)
        {
            filtradas = filtradas.Where(h => h.TipoTramite == Tipo.Value);
        }

        if (Alcance.HasValue)
        {
            filtradas = filtradas.Where(h => h.Alcance == Alcance.Value);
        }

        var desc = string.Equals(Dir, "desc", StringComparison.OrdinalIgnoreCase);
        filtradas = (Orden ?? "exp").ToLowerInvariant() switch
        {
            "tit" => desc
                ? filtradas.OrderByDescending(h => h.TitularNombre, StringComparer.OrdinalIgnoreCase)
                : filtradas.OrderBy(h => h.TitularNombre, StringComparer.OrdinalIgnoreCase),
            "est" => desc
                ? filtradas.OrderByDescending(h => h.Estado)
                : filtradas.OrderBy(h => h.Estado),
            _ => desc
                ? filtradas.OrderByDescending(h => h.NumeroExpediente, StringComparer.OrdinalIgnoreCase)
                : filtradas.OrderBy(h => h.NumeroExpediente, StringComparer.OrdinalIgnoreCase)
        };

        Habilitaciones = filtradas.ToList();
    }

    private static string EscaparCsv(string valor) =>
        valor.Contains(';') || valor.Contains('"')
            ? $"\"{valor.Replace("\"", "\"\"")}\""
            : valor;
}
