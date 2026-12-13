using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages;

[AllowAnonymous]
public sealed class VerificarModel(IHabilitacionesWebService servicio) : PageModel
{
    public string CodigoIngresado { get; private set; } = string.Empty;
    public string HabilitacionIngresada { get; private set; } = string.Empty;
    public string ResolucionIngresada { get; private set; } = string.Empty;
    public string DniIngresado { get; private set; } = string.Empty;
    public bool SeConsulto { get; private set; }
    public string? ErrorValidacion { get; private set; }
    public bool Encontrada { get; private set; }
    public bool EsValida { get; private set; }
    public string EstadoTexto { get; private set; } = string.Empty;
    public string NumeroLicencia { get; private set; } = string.Empty;
    public string NumeroExpediente { get; private set; } = string.Empty;
    public string TitularPublico { get; private set; } = string.Empty;
    public string AlcanceTexto { get; private set; } = string.Empty;
    public string VigenciaTexto { get; private set; } = string.Empty;
    public string CodigoVerificacion { get; private set; } = string.Empty;
    public IReadOnlyList<UnidadVerificadaDto> Unidades { get; private set; } = [];

    public IActionResult OnGet(
        string? codigo = null,
        string? habilitacion = null,
        string? resolucion = null,
        string? dni = null)
    {
        Encontrada = false;
        EsValida = false;
        SeConsulto = false;
        ErrorValidacion = null;
        EstadoTexto = string.Empty;
        NumeroLicencia = string.Empty;
        NumeroExpediente = string.Empty;
        TitularPublico = string.Empty;
        AlcanceTexto = string.Empty;
        VigenciaTexto = string.Empty;
        CodigoVerificacion = string.Empty;
        Unidades = [];

        CodigoIngresado = (codigo ?? string.Empty).Trim().ToUpperInvariant();
        HabilitacionIngresada = (habilitacion ?? string.Empty).Trim().ToUpperInvariant();
        ResolucionIngresada = (resolucion ?? string.Empty).Trim().ToUpperInvariant();
        DniIngresado = (dni ?? string.Empty).Trim();

        HabilitacionDetalleDto? item = null;

        if (!string.IsNullOrWhiteSpace(CodigoIngresado))
        {
            SeConsulto = true;
            item = servicio.ObtenerPorCodigoVerificacion(CodigoIngresado);
        }
        else if (!string.IsNullOrWhiteSpace(HabilitacionIngresada)
                 || !string.IsNullOrWhiteSpace(ResolucionIngresada)
                 || !string.IsNullOrWhiteSpace(DniIngresado))
        {
            SeConsulto = true;
            if (string.IsNullOrWhiteSpace(HabilitacionIngresada)
                || string.IsNullOrWhiteSpace(ResolucionIngresada)
                || string.IsNullOrWhiteSpace(DniIngresado))
            {
                ErrorValidacion = "Completá los tres datos obligatorios: N° de habilitación, N° de resolución/expediente y DNI/CUIT del titular.";
                return Page();
            }

            item = servicio.CorroborarPublicamente(HabilitacionIngresada, ResolucionIngresada, DniIngresado);
        }

        if (item is null)
        {
            return Page();
        }

        var eval = CredencialHabilitacionUi.Evaluar(item);
        Encontrada = true;
        EsValida = eval.EsValida;
        EstadoTexto = eval.EstadoTexto;
        NumeroLicencia = eval.NumeroLicenciaTexto;
        NumeroExpediente = item.NumeroExpediente;
        TitularPublico = CredencialHabilitacionUi.OcultarTitularParaPublico(item.TitularNombre, item.TipoTitular);
        AlcanceTexto = eval.AlcanceTexto;
        VigenciaTexto = eval.VigenciaTexto;
        CodigoVerificacion = eval.CodigoVerificacion;
        Unidades = item.Unidades
            .Select(u => new UnidadVerificadaDto(
                DetalleExpedienteUi.FormatearPatente(u.Dominio),
                u.MarcaModelo,
                u.AnioFabricacion,
                u.CapacidadAsientos,
                u.VencimientoVtv >= DateOnly.FromDateTime(DateTime.Today)))
            .ToList();

        return Page();
    }

    public sealed record UnidadVerificadaDto(
        string Dominio,
        string MarcaModelo,
        int AnioFabricacion,
        int CapacidadAsientos,
        bool VtvVigente);
}
