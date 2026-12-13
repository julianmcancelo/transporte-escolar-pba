using System.Globalization;
using System.Text;
using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Web.Models;

public sealed record PillEstadoDetalle(
    string Texto,
    string BgHex,
    string FgHex,
    string BdHex,
    string DotHex);

public enum EstadoPasoStepper
{
    Hecho = 0,
    Actual = 1,
    Pendiente = 2,
    ActualAlerta = 3
}

public sealed record PasoStepperDetalle(
    int Numero,
    string Nombre,
    string Subtitulo,
    EstadoPasoStepper Estado,
    bool EsUltimo);

public sealed record StepperDetalleDto(
    bool EnFlujo,
    string? MensajeCierre,
    IReadOnlyList<PasoStepperDetalle> Pasos);

public sealed record AccionDetalleUi(
    AccionHabilitacion Accion,
    string Etiqueta,
    string Variante,
    bool RequiereChecklistCompleto,
    bool Deshabilitada);

public sealed record GrupoDocumentalDef(
    string Clave,
    string Nombre,
    IReadOnlyList<TipoDocumento> Tipos);

public sealed record GrupoDocumentalDto(
    string Clave,
    string Nombre,
    int PresentadosGrupo,
    int TotalGrupo,
    IReadOnlyList<ItemDocumentalDto> Items);

public sealed record ItemDocumentalDto(
    TipoDocumento Tipo,
    string Letra,
    string NombreCorto,
    string DescripcionCompleta,
    bool Presentado,
    string? Observacion);

public sealed record VencimientoDetalleDto(
    string Nombre,
    DateOnly Fecha,
    int DiasRestantes,
    int PorcentajeBarra,
    string Nivel);

public sealed record ColegiosBusquedaResultadoDto(
    IReadOnlyList<ColegioPadronDto> Items,
    int TotalCoincidencias,
    string ResumenTexto);

/// <summary>
/// Helpers puros de presentación para /Habilitaciones/Detalle/{id}.
/// No altera reglas de negocio del dominio ni transiciones válidas.
/// </summary>
public static class DetalleExpedienteUi
{
    public const int MaxResultadosColegios = 60;

    public static IReadOnlyList<GrupoDocumentalDef> GruposDocumentales { get; } =
    [
        new("titular", "Titular",
        [
            TipoDocumento.DniOEstatutos,
            TipoDocumento.DomicilioYCorreo,
            TipoDocumento.LibreDeudaAlimentaria,
            TipoDocumento.FormularioSolicitud
        ]),
        new("fiscal", "Fiscal y pagos",
        [
            TipoDocumento.Tasas,
            TipoDocumento.ConstanciaAfip,
            TipoDocumento.CumplimientoImpositivo
        ]),
        new("vehiculo", "Vehículo",
        [
            TipoDocumento.TituloYDdjjRadicacion,
            TipoDocumento.PolizaYConstanciaPago,
            TipoDocumento.VtvTransportePasajeros,
            TipoDocumento.CertificadoDesinfeccion
        ]),
        new("personal", "Personal",
        [
            TipoDocumento.NominaConductores,
            TipoDocumento.NominaCeladores
        ])
    ];

    public static string ObtenerLetra(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.DniOEstatutos => "a",
        TipoDocumento.DomicilioYCorreo => "b",
        TipoDocumento.LibreDeudaAlimentaria => "c",
        TipoDocumento.TituloYDdjjRadicacion => "d",
        TipoDocumento.PolizaYConstanciaPago => "e",
        TipoDocumento.NominaConductores => "f",
        TipoDocumento.Tasas => "g",
        TipoDocumento.VtvTransportePasajeros => "h",
        TipoDocumento.CertificadoDesinfeccion => "i",
        TipoDocumento.NominaCeladores => "j",
        TipoDocumento.FormularioSolicitud => "k",
        TipoDocumento.ConstanciaAfip => "l",
        TipoDocumento.CumplimientoImpositivo => "m",
        _ => "-"
    };

    public static string ObtenerNombreCorto(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.DniOEstatutos => "DNI del titular / estatutos",
        TipoDocumento.DomicilioYCorreo => "Domicilio legal y correo",
        TipoDocumento.LibreDeudaAlimentaria => "Libre Deuda Alimentaria",
        TipoDocumento.TituloYDdjjRadicacion => "Título y DDJJ de radicación",
        TipoDocumento.PolizaYConstanciaPago => "Póliza de seguro y pago",
        TipoDocumento.NominaConductores => "Nómina de conductores (cat. D)",
        TipoDocumento.Tasas => "Pago de tasas administrativas",
        TipoDocumento.VtvTransportePasajeros => "VTV transporte de pasajeros",
        TipoDocumento.CertificadoDesinfeccion => "Certificado de desinfección",
        TipoDocumento.NominaCeladores => "Nómina de celadores",
        TipoDocumento.FormularioSolicitud => "Formulario de solicitud",
        TipoDocumento.ConstanciaAfip => "Constancia ARCA / AFIP",
        TipoDocumento.CumplimientoImpositivo => "Cumplimiento impositivo",
        _ => tipo.ToString()
    };

    public static string ObtenerClaveGrupo(TipoDocumento tipo)
    {
        foreach (var grupo in GruposDocumentales)
        {
            if (grupo.Tipos.Contains(tipo)) return grupo.Clave;
        }
        return "titular";
    }

    public static IReadOnlyList<GrupoDocumentalDto> ConstruirGruposDocumentales(
        IReadOnlyList<DocumentoChecklistDto> checklist,
        bool soloPendientes,
        out int presentadosTotales,
        out int pendientesTotales,
        out IReadOnlyList<(string Letra, string NombreCorto)> faltantesResumen)
    {
        var porTipo = checklist.ToDictionary(x => x.Tipo);
        presentadosTotales = checklist.Count(x => x.Presentado);
        pendientesTotales = checklist.Count - presentadosTotales;

        var faltantes = new List<(string Letra, string NombreCorto)>();
        foreach (var grupo in GruposDocumentales)
        {
            foreach (var tipo in grupo.Tipos)
            {
                if (porTipo.TryGetValue(tipo, out var doc) && !doc.Presentado)
                {
                    faltantes.Add((ObtenerLetra(tipo), ObtenerNombreCorto(tipo)));
                }
            }
        }
        faltantesResumen = faltantes.OrderBy(f => f.Letra, StringComparer.Ordinal).ToList();

        var resultado = new List<GrupoDocumentalDto>();
        foreach (var grupo in GruposDocumentales)
        {
            var itemsGrupo = new List<ItemDocumentalDto>();
            var okGrupo = 0;

            foreach (var tipo in grupo.Tipos)
            {
                if (!porTipo.TryGetValue(tipo, out var doc)) continue;
                if (doc.Presentado) okGrupo++;
                if (soloPendientes && doc.Presentado) continue;

                itemsGrupo.Add(new ItemDocumentalDto(
                    doc.Tipo,
                    ObtenerLetra(doc.Tipo),
                    ObtenerNombreCorto(doc.Tipo),
                    doc.Descripcion,
                    doc.Presentado,
                    doc.Observacion));
            }

            if (itemsGrupo.Count > 0)
            {
                resultado.Add(new GrupoDocumentalDto(
                    grupo.Clave,
                    grupo.Nombre,
                    okGrupo,
                    grupo.Tipos.Count,
                    itemsGrupo));
            }
        }

        return resultado;
    }

    public static PillEstadoDetalle ObtenerPillEstado(EstadoHabilitacion estado) => estado switch
    {
        EstadoHabilitacion.BORRADOR => new("Borrador", "#EEF2F4", "#41505A", "#B7C4CB", "#7B8890"),
        EstadoHabilitacion.PRESENTADA => new("Presentada", "#E3F3FB", "#00507A", "#7CC8EE", "#009FE3"),
        EstadoHabilitacion.EN_REVISION => new("En revisión", "#FFF2DC", "#7A4200", "#F0C27A", "#D98A1C"),
        EstadoHabilitacion.OBSERVADA => new("Observada", "#FFF2DC", "#7A4200", "#C27A12", "#C27A12"),
        EstadoHabilitacion.RECHAZADA => new("Rechazada", "#FDE8E8", "#8B1E1E", "#F5B4B4", "#C53030"),
        EstadoHabilitacion.DESISTIDA => new("Desistida", "#EEF2F4", "#41505A", "#B7C4CB", "#7B8890"),
        EstadoHabilitacion.DICTAMEN_FAVORABLE => new("Dictamen favorable", "#E2F3F1", "#0B5E55", "#86CFC4", "#1F9A8A"),
        EstadoHabilitacion.RESOLUCION_EMITIDA => new("Resolución emitida", "#E3F3FB", "#00507A", "#009FE3", "#00699C"),
        EstadoHabilitacion.HABILITADA => new("Habilitada", "#E5F4EC", "#1E6B44", "#8FD0AC", "#1E7A4C"),
        EstadoHabilitacion.SUSPENDIDA => new("Suspendida", "#FDEBDD", "#8A3A00", "#F2B27D", "#C25A0A"),
        EstadoHabilitacion.VENCIDA => new("Vencida", "#FDE8E8", "#8B1E1E", "#F5B4B4", "#C53030"),
        EstadoHabilitacion.FINALIZADA => new("Finalizada", "#EEF2F4", "#41505A", "#B7C4CB", "#7B8890"),
        _ => new(estado.ToString(), "#EEF2F4", "#41505A", "#B7C4CB", "#7B8890")
    };

    public static StepperDetalleDto ObtenerStepper(EstadoHabilitacion estado)
    {
        if (estado == EstadoHabilitacion.SUSPENDIDA)
        {
            return new(false, "Habilitación suspendida. Podés reactivarla o finalizar la vigencia desde Próximo paso.", []);
        }

        if (estado is EstadoHabilitacion.DESISTIDA or EstadoHabilitacion.RECHAZADA or EstadoHabilitacion.VENCIDA or EstadoHabilitacion.FINALIZADA)
        {
            var textoEstado = ObtenerPillEstado(estado).Texto;
            return new(false, $"Trámite cerrado ({textoEstado}). Consultá los movimientos en la solapa Historial.", []);
        }

        var etapas = new List<(string Nombre, string Subtitulo)>
        {
            ("Presentada", "Ingreso del trámite"),
            estado == EstadoHabilitacion.OBSERVADA
                ? ("Observada", "Subsanación pendiente")
                : ("En revisión", "Control documental"),
            ("Dictamen favorable", "Aprobación técnica"),
            ("Resolución emitida", "Acto administrativo"),
            ("Habilitada", "Credencial vigente")
        };

        if (estado == EstadoHabilitacion.BORRADOR)
        {
            etapas.Insert(0, ("Borrador", "Carga inicial"));
        }

        var idxActual = estado switch
        {
            EstadoHabilitacion.BORRADOR => 0,
            EstadoHabilitacion.PRESENTADA => 0,
            EstadoHabilitacion.EN_REVISION => 1,
            EstadoHabilitacion.OBSERVADA => 1,
            EstadoHabilitacion.DICTAMEN_FAVORABLE => 2,
            EstadoHabilitacion.RESOLUCION_EMITIDA => 3,
            EstadoHabilitacion.HABILITADA => 4,
            _ => 0
        };

        var pasos = new List<PasoStepperDetalle>(etapas.Count);
        for (var i = 0; i < etapas.Count; i++)
        {
            var estPaso = i < idxActual
                ? EstadoPasoStepper.Hecho
                : i == idxActual
                    ? (estado == EstadoHabilitacion.OBSERVADA ? EstadoPasoStepper.ActualAlerta : EstadoPasoStepper.Actual)
                    : EstadoPasoStepper.Pendiente;

            pasos.Add(new PasoStepperDetalle(
                i + 1,
                etapas[i].Nombre,
                etapas[i].Subtitulo,
                estPaso,
                i == etapas.Count - 1));
        }

        return new(true, null, pasos);
    }

    public static IReadOnlyList<AccionDetalleUi> ObtenerAcciones(EstadoHabilitacion estado, int pendientes)
    {
        var reales = EstadoHabilitacionUi.ObtenerAccionesDisponibles(estado);
        var lista = new List<AccionDetalleUi>(reales.Count);

        foreach (var (accion, etiqueta, _) in reales)
        {
            var variante = accion switch
            {
                AccionHabilitacion.Presentar
                    or AccionHabilitacion.TomarRevision
                    or AccionHabilitacion.DictamenFavorable
                    or AccionHabilitacion.EmitirResolucion
                    or AccionHabilitacion.Notificar
                    or AccionHabilitacion.Reactivar => "primary",
                AccionHabilitacion.Suspender
                    or AccionHabilitacion.Observar
                    or AccionHabilitacion.Rechazar => "warn",
                AccionHabilitacion.Finalizar => "dark",
                _ => "ghost"
            };

            var requiereCompleto = accion is AccionHabilitacion.Presentar or AccionHabilitacion.DictamenFavorable;
            var deshabilitada = requiereCompleto && pendientes > 0;

            lista.Add(new AccionDetalleUi(accion, etiqueta, variante, requiereCompleto, deshabilitada));
        }

        return lista;
    }

    public static string FormatearPatente(string? dominio)
    {
        var limpio = new string((dominio ?? string.Empty)
            .Trim()
            .ToUpperInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());

        if (limpio.Length == 7 && char.IsLetter(limpio[0]) && char.IsLetter(limpio[1])
            && char.IsDigit(limpio[2]) && char.IsDigit(limpio[3]) && char.IsDigit(limpio[4])
            && char.IsLetter(limpio[5]) && char.IsLetter(limpio[6]))
        {
            return $"{limpio[..2]} {limpio.Substring(2, 3)} {limpio[5..]}";
        }

        if (limpio.Length == 6 && char.IsLetter(limpio[0]) && char.IsLetter(limpio[1]) && char.IsLetter(limpio[2]))
        {
            return $"{limpio[..3]} {limpio[3..]}";
        }

        return (dominio ?? string.Empty).Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Modelo nuevo (Mercosur, desde 2016): 2 letras + 3 dígitos + 2 letras (AA 123 BB).
    /// El modelo viejo (hasta 2015) es 3 letras + 3 dígitos (ABC 123).
    /// </summary>
    public static bool EsPatenteMercosur(string? dominio)
    {
        var limpio = new string((dominio ?? string.Empty)
            .Trim()
            .ToUpperInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());

        return limpio.Length == 7
            && char.IsLetter(limpio[0]) && char.IsLetter(limpio[1])
            && char.IsDigit(limpio[2]) && char.IsDigit(limpio[3]) && char.IsDigit(limpio[4])
            && char.IsLetter(limpio[5]) && char.IsLetter(limpio[6]);
    }

    /// <summary>Texto de la franja superior de la chapa según el modelo.</summary>
    public static string BandaPatente(string? dominio) =>
        EsPatenteMercosur(dominio) ? "REPÚBLICA ARGENTINA" : "ARGENTINA";

    /// <summary>Sufijo de clase CSS: "mercosur" o "vieja".</summary>
    public static string ModeloPatente(string? dominio) =>
        EsPatenteMercosur(dominio) ? "mercosur" : "vieja";

    public static VencimientoDetalleDto CalcularVencimiento(string nombre, DateOnly fecha, DateOnly hoy)
    {
        var dias = fecha.DayNumber - hoy.DayNumber;
        var pct = dias <= 0 ? 0 : Math.Clamp((int)Math.Round(dias / 365.0 * 100.0), 4, 100);
        var nivel = dias < 0 ? "danger" : dias < 30 ? "warn" : "ok";
        return new(nombre, fecha, dias, pct, nivel);
    }

    public static ColegiosBusquedaResultadoDto FiltrarYDepurarColegios(
        IReadOnlyList<ColegioPadronDto> catalogo,
        string? busqueda,
        string? nivel)
    {
        // Depurar duplicados equivalentes (ej. con o sin tilde / espacios) conservando preferentemente el que tiene tilde
        var dedup = new Dictionary<string, ColegioPadronDto>(StringComparer.Ordinal);
        foreach (var item in catalogo)
        {
            var clave = NormalizarClaveCatalogo(item.Nombre);
            if (string.IsNullOrEmpty(clave)) continue;

            if (!dedup.TryGetValue(clave, out var existente) ||
                (!ContieneTilde(existente.Nombre) && ContieneTilde(item.Nombre)))
            {
                dedup[clave] = item;
            }
        }

        var nivelFiltro = string.IsNullOrWhiteSpace(nivel) || nivel.Equals("Todos", StringComparison.OrdinalIgnoreCase)
            ? null
            : nivel.Trim();
        var qNorm = NormalizarTextoBusqueda(busqueda);

        var filtrados = dedup.Values
            .Where(c => nivelFiltro is null || c.Nivel.Equals(nivelFiltro, StringComparison.OrdinalIgnoreCase))
            .Where(c => string.IsNullOrEmpty(qNorm) || NormalizarTextoBusqueda(c.Nombre).Contains(qNorm, StringComparison.Ordinal))
            .OrderBy(c => c.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var total = filtrados.Count;
        var acotados = filtrados.Count > MaxResultadosColegios
            ? filtrados.Take(MaxResultadosColegios).ToList()
            : filtrados;

        var resumen = total == 0
            ? "Sin resultados para esa búsqueda."
            : total > MaxResultadosColegios
                ? $"Mostrando {MaxResultadosColegios} de {total} establecimientos. Afiná la búsqueda para ver más."
                : total == 1
                    ? "1 establecimiento."
                    : $"{total} establecimientos.";

        return new(acotados, total, resumen);
    }

    public static string ColorDotAuditoria(string? accion)
    {
        var a = NormalizarTextoBusqueda(accion);
        if (a.Contains("notificar", StringComparison.Ordinal) || a.Contains("habilit", StringComparison.Ordinal) || a.Contains("reactivar", StringComparison.Ordinal))
            return "#1E7A4C";
        if (a.Contains("dictamen", StringComparison.Ordinal) || a.Contains("aprob", StringComparison.Ordinal))
            return "#1F9A8A";
        if (a.Contains("observ", StringComparison.Ordinal) || a.Contains("suspend", StringComparison.Ordinal))
            return "#C25A0A";
        if (a.Contains("rechaz", StringComparison.Ordinal))
            return "#C53030";
        if (a.Contains("desist", StringComparison.Ordinal) || a.Contains("finaliz", StringComparison.Ordinal))
            return "#7B8890";
        if (a.Contains("revision", StringComparison.Ordinal) || a.Contains("checklist", StringComparison.Ordinal) || a.Contains("document", StringComparison.Ordinal))
            return "#D98A1C";
        return "#009FE3";
    }

    public static string NormalizarTextoBusqueda(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        var formD = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string NormalizarClaveCatalogo(string? nombre)
    {
        var n = NormalizarTextoBusqueda(nombre)
            .Replace("n°", "n", StringComparison.Ordinal)
            .Replace("nº", "n", StringComparison.Ordinal)
            .Replace("n.", "n", StringComparison.Ordinal);

        var sb = new StringBuilder(n.Length);
        var ultimoEspacio = false;
        foreach (var ch in n)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!ultimoEspacio)
                {
                    sb.Append(' ');
                    ultimoEspacio = true;
                }
            }
            else
            {
                sb.Append(ch);
                ultimoEspacio = false;
            }
        }
        return sb.ToString().Trim();
    }

    private static bool ContieneTilde(string texto)
    {
        foreach (var ch in texto)
        {
            if ("áéíóúÁÉÍÓÚñÑüÜ".IndexOf(ch) >= 0) return true;
        }
        return false;
    }
}
