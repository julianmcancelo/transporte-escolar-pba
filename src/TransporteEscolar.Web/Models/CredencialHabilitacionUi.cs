using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Web.Models;

public sealed record CredencialRequisitoDto(
    string Nombre,
    bool Cumplido,
    string Detalle);

public sealed record CredencialEvaluacionDto(
    bool EsValida,
    bool MostrarMarcaDeAgua,
    bool TieneLicencia,
    string NumeroLicenciaTexto,
    string CodigoVerificacion,
    string EstadoTexto,
    string EstadoColorHex,
    string AlcanceTexto,
    string VigenciaTexto,
    string FechaEmisionTexto,
    UnidadVehiculoDto? UnidadPrincipal,
    string PatentePrincipal,
    int UnidadesAdicionales,
    IReadOnlyList<string> Conductores,
    IReadOnlyList<string> Celadores,
    IReadOnlyList<string> Colegios,
    IReadOnlyList<CredencialRequisitoDto> Requisitos,
    int RequisitosFaltantes,
    string PanelResumenTexto,
    string PanelResumenColorHex,
    string BotonImprimirTexto,
    string TabCompletarExpediente);

/// <summary>
/// Evaluador puro de estado, requisitos y texto público para la credencial (Res. 122/2018).
/// </summary>
public static class CredencialHabilitacionUi
{
    public static CredencialEvaluacionDto Evaluar(
        HabilitacionDetalleDto h,
        IReadOnlyList<string>? conductoresOverride = null,
        IReadOnlyList<string>? celadoresOverride = null,
        IReadOnlyList<string>? colegiosOverride = null)
    {
        ArgumentNullException.ThrowIfNull(h);

        var habilitada = h.Estado == EstadoHabilitacion.HABILITADA;
        var tieneLicencia = !string.IsNullOrWhiteSpace(h.NumeroLicencia);
        var esValida = habilitada && tieneLicencia;
        var mostrarMarcaDeAgua = !esValida;

        var numeroLicenciaTexto = tieneLicencia ? h.NumeroLicencia!.Trim() : "Pendiente";
        var anioCodigo = h.FechaInicioCiclo?.Year ?? DateTime.Today.Year;
        var codigoVerificacion = $"{h.Id.ToUpperInvariant()}-{anioCodigo}";

        var pill = DetalleExpedienteUi.ObtenerPillEstado(h.Estado);
        var estadoColor = habilitada ? "#1E6B44" : pill.FgHex;

        var alcanceTexto = h.Alcance == AlcanceServicio.Comunal
            ? (!string.IsNullOrWhiteSpace(h.Partido) ? $"Comunal · {h.Partido}" : "Comunal")
            : (!string.IsNullOrWhiteSpace(h.Partido) ? $"Intercomunal · {h.Partido}" : "Intercomunal · PBA");

        var vigenciaTexto = esValida && h.VencimientoHabilitacion is { } vto
            ? $"Hasta {vto:dd/MM/yyyy}"
            : esValida && h.FechaInicioCiclo is { } ini
                ? $"Ciclo lectivo {ini.Year}"
                : "Ciclo lectivo";

        var fechaEmisionTexto = esValida && h.FechaEmisionCredencial is { } fem
            ? fem.ToLocalTime().ToString("dd/MM/yyyy")
            : "sin emitir";

        var unidadPrincipal = h.Unidades.Count > 0 ? h.Unidades[0] : null;
        var patentePrincipal = unidadPrincipal is not null
            ? DetalleExpedienteUi.FormatearPatente(unidadPrincipal.Dominio)
            : "Sin unidad";
        var unidadesAdicionales = Math.Max(0, h.Unidades.Count - 1);

        var conductores = LimpiarLista(conductoresOverride is { Count: > 0 } ? conductoresOverride : h.ConductoresAsignados);
        var celadores = LimpiarLista(celadoresOverride is { Count: > 0 } ? celadoresOverride : h.CeladoresAsignados);
        var colegios = LimpiarLista(colegiosOverride is { Count: > 0 } ? colegiosOverride : h.ColegiosAsignados);

        var requisitos = new List<CredencialRequisitoDto>(5)
        {
            new("Trámite habilitado", habilitada, habilitada ? "Habilitada" : pill.Texto),
            new("N° de licencia (art. 10)", tieneLicencia, tieneLicencia ? numeroLicenciaTexto : "Pendiente"),
            new("Chofer D2 designado", conductores.Count > 0, conductores.Count > 0 ? $"{conductores.Count} designado(s)" : "Sin designar"),
            new("Celador designado", celadores.Count > 0, celadores.Count > 0 ? $"{celadores.Count} designado(s)" : "Sin designar"),
            new("Establecimiento asignado", colegios.Count > 0, colegios.Count > 0 ? $"{colegios.Count} asignado(s)" : "Sin designar")
        };

        var faltantes = requisitos.Count(r => !r.Cumplido);
        string panelResumenTexto;
        string panelResumenColor;
        if (faltantes == 0)
        {
            panelResumenTexto = "Lista para emitir.";
            panelResumenColor = "#1E6B44";
        }
        else if (mostrarMarcaDeAgua)
        {
            panelResumenTexto = faltantes == 1
                ? "Falta 1 requisito: por ahora es solo vista previa."
                : $"Faltan {faltantes} requisitos: por ahora es solo vista previa.";
            panelResumenColor = "#7A4200";
        }
        else
        {
            panelResumenTexto = "Habilitada para emitir. Podés completar la nómina en el expediente.";
            panelResumenColor = "#7A4200";
        }

        var botonImprimirTexto = esValida ? "Imprimir / Guardar PDF" : "Imprimir vista previa";
        var tabCompletar = mostrarMarcaDeAgua ? "resumen" : "des";

        return new CredencialEvaluacionDto(
            esValida,
            mostrarMarcaDeAgua,
            tieneLicencia,
            numeroLicenciaTexto,
            codigoVerificacion,
            pill.Texto,
            estadoColor,
            alcanceTexto,
            vigenciaTexto,
            fechaEmisionTexto,
            unidadPrincipal,
            patentePrincipal,
            unidadesAdicionales,
            conductores,
            celadores,
            colegios,
            requisitos,
            faltantes,
            panelResumenTexto,
            panelResumenColor,
            botonImprimirTexto,
            tabCompletar);
    }

    public static IReadOnlyList<string> ResolverVinculos(IReadOnlyList<string>? persistidos, string? tempDataTexto)
    {
        var limpiaPersistidos = LimpiarLista(persistidos);
        if (limpiaPersistidos.Count > 0)
        {
            return limpiaPersistidos;
        }

        if (string.IsNullOrWhiteSpace(tempDataTexto))
        {
            return [];
        }

        return LimpiarLista(tempDataTexto.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    public static string OcultarTitularParaPublico(string? titularNombre, TipoTitular tipoTitular)
    {
        var texto = (titularNombre ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(texto)) return "No informado";
        if (tipoTitular == TipoTitular.PersonaJuridica) return texto;

        var comaIdx = texto.IndexOf(',');
        if (comaIdx >= 0)
        {
            var apellidos = InicialesDePalabras(texto[..comaIdx]);
            var nombres = InicialesDePalabras(texto[(comaIdx + 1)..]);
            return string.IsNullOrEmpty(nombres) ? apellidos : $"{apellidos}, {nombres}";
        }

        return InicialesDePalabras(texto);
    }

    private static string InicialesDePalabras(string segmento)
    {
        var palabras = segmento.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', palabras.Select(p => $"{char.ToUpperInvariant(p[0])}."));
    }

    private static IReadOnlyList<string> LimpiarLista(IReadOnlyList<string>? origen)
    {
        if (origen is null || origen.Count == 0) return [];

        return origen
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Where(x =>
                !x.Equals("Sin asignar", StringComparison.OrdinalIgnoreCase) &&
                !x.Equals("Según nómina en legajo", StringComparison.OrdinalIgnoreCase) &&
                !x.Equals("Según recorrido autorizado", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
