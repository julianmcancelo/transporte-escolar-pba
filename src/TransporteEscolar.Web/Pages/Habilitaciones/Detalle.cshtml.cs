using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Persistence;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Security.FirmaDigital;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

public sealed record DetalleDocFilaVm(
    string ExpedienteId,
    ItemDocumentalDto Item,
    bool SoloPendientes);

public sealed record DetalleDocOobVm(
    DetalleModel Detalle,
    DetalleDocFilaVm Fila,
    GrupoDocumentalDto? Grupo);

public sealed class DetalleModel(
    IHabilitacionesWebService servicio,
    IPadronService padron,
    IAlmacenamientoResoluciones? almacenamiento = null,
    INotificacionResolucionService? notificacion = null,
    IValidadorFirmaPdf? validadorFirma = null) : PageModel
{
    public HabilitacionDetalleDto Habilitacion { get; private set; } = default!;
    public IReadOnlyList<PersonaPadronDto> PersonasDisponibles { get; private set; } = [];
    public IReadOnlyList<ColegioPadronDto> ColegiosDisponibles { get; private set; } = [];

    public string TabActiva { get; private set; } = "resumen";
    public bool SoloPendientes { get; private set; }
    public string BusquedaColegio { get; private set; } = string.Empty;
    public string NivelColegio { get; private set; } = "Todos";

    public IReadOnlyList<GrupoDocumentalDto> GruposDocumentales { get; private set; } = [];
    public IReadOnlyList<(string Letra, string NombreCorto)> FaltantesResumen { get; private set; } = [];
    public int CantidadPresentados { get; private set; }
    public int CantidadPendientes { get; private set; }
    public int PorcentajeChecklist { get; private set; }
    public string TextoResumenChecklist { get; private set; } = string.Empty;

    public PillEstadoDetalle PillEstado { get; private set; } = default!;
    public StepperDetalleDto Stepper { get; private set; } = default!;
    public IReadOnlyList<AccionDetalleUi> AccionesDisponibles { get; private set; } = [];
    public bool RequiereAvisoPendientes { get; private set; }
    public bool PuedeEmitirCredencial { get; private set; }
    public DateTimeOffset FechaIngreso { get; private set; }

    public IReadOnlyList<string> ConductoresActuales { get; private set; } = [];
    public IReadOnlyList<string> CeladoresActuales { get; private set; } = [];
    public IReadOnlyList<string> ColegiosActuales { get; private set; } = [];
    public ColegiosBusquedaResultadoDto BusquedaColegiosResultado { get; private set; } = default!;

    [TempData]
    public string? MensajeEstado { get; set; }

    public IActionResult OnGet(string id, string? tab = null, bool pend = false, string? q = null, string? nivel = null)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        if (!CargarEstado(id, tab, pend, q, nivel))
        {
            return NotFound();
        }

        return Page();
    }

    public IActionResult OnGetTab(string id, string tab = "resumen", bool pend = false, string? q = null, string? nivel = null)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        if (!CargarEstado(id, tab, pend, q, nivel))
        {
            return NotFound();
        }

        return Partial("_DetalleTabRespuesta", this);
    }

    public IActionResult OnGetBuscarColegios(string id, string? q = null, string? nivel = null, List<string>? colegios = null)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        if (!CargarEstado(id, "des", false, q, nivel, colegios))
        {
            return NotFound();
        }

        return Partial("_DetalleColegiosResultados", this);
    }

    public IActionResult OnPostToggleDocumento(string id, TipoDocumento tipo, bool presentado, bool pend = false)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab) || !PuedeMutarExpediente()) return Forbid();

        var usuario = User?.Identity?.Name ?? "operador.web";
        var actualizado = servicio.ActualizarChecklist(id, tipo, !presentado, null, usuario);
        if (!actualizado)
        {
            return NotFound();
        }

        if (!CargarEstado(id, "doc", pend, null, null))
        {
            return NotFound();
        }

        if (EsSolicitudHtmx())
        {
            var nombreCorto = DetalleExpedienteUi.ObtenerNombreCorto(tipo);
            var estadoNuevo = !presentado ? "presentado" : "pendiente";
            AgregarHeaderToast($"Inciso {DetalleExpedienteUi.ObtenerLetra(tipo)}) {nombreCorto}: marcado {estadoNuevo}.");

            var docItem = Habilitacion.Checklist.First(d => d.Tipo == tipo);
            var filaVm = new DetalleDocFilaVm(
                id,
                new ItemDocumentalDto(
                    docItem.Tipo,
                    DetalleExpedienteUi.ObtenerLetra(docItem.Tipo),
                    nombreCorto,
                    docItem.Descripcion,
                    docItem.Presentado,
                    docItem.Observacion),
                pend);

            var claveGrupo = DetalleExpedienteUi.ObtenerClaveGrupo(tipo);
            var todosGrupos = DetalleExpedienteUi.ConstruirGruposDocumentales(
                Habilitacion.Checklist,
                false,
                out _,
                out _,
                out _);
            var grupoActual = todosGrupos.FirstOrDefault(g => g.Clave == claveGrupo);

            return Partial("_DetalleDocOob", new DetalleDocOobVm(this, filaVm, grupoActual));
        }

        MensajeEstado = "Checklist documental actualizado.";
        return RedirectToPage(new { id, tab = "doc", pend = pend ? (bool?)true : null });
    }

    public IActionResult OnPostMarcarTodoPresentado(string id, bool pend = false)
    {
        var usuario = User?.Identity?.Name ?? "operador.web";
        var hab = servicio.ObtenerPorId(id);
        if (hab is null)
        {
            return NotFound();
        }
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab) || !PuedeMutarExpediente())
        {
            return Forbid();
        }

        var cantidad = servicio.MarcarTodosDocumentosPresentados(id, usuario);
        if (!CargarEstado(id, "doc", pend, null, null))
        {
            return NotFound();
        }

        var msg = cantidad > 0
            ? "Checklist completo."
            : "Todos los requisitos ya estaban presentados.";

        if (EsSolicitudHtmx())
        {
            AgregarHeaderToast(msg);
            return Partial("_DetalleMarcarTodoOob", this);
        }

        MensajeEstado = msg;
        return RedirectToPage(new { id, tab = "doc" });
    }

    public IActionResult OnPostAsignarVinculos(string id, List<string>? conductores, List<string>? celadores, List<string>? colegios)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null)
        {
            return NotFound();
        }
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab) || !PuedeMutarExpediente())
        {
            return Forbid();
        }

        var chLimpios = (conductores ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var ceLimpios = (celadores ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var coLimpios = (colegios ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var chTexto = chLimpios.Count > 0 ? string.Join(" | ", chLimpios) : "Sin asignar";
        var ceTexto = ceLimpios.Count > 0 ? string.Join(" | ", ceLimpios) : "Sin asignar";
        var coTexto = coLimpios.Count > 0 ? string.Join(" | ", coLimpios) : "Sin asignar";

        var usuario = User?.Identity?.Name ?? "operador.web";
        servicio.ActualizarVinculos(id, chLimpios, ceLimpios, coLimpios, usuario);

        if (TempData is not null)
        {
            TempData["Conductor_" + id] = chTexto;
            TempData["Celador_" + id] = ceTexto;
            TempData["Colegio_" + id] = coTexto;
            TempData.Keep();
        }

        if (!CargarEstado(id, "des", false, null, null))
        {
            return NotFound();
        }

        if (EsSolicitudHtmx())
        {
            AgregarHeaderToast("Designación guardada.");
            return Partial("_DetalleDesignacionOob", this);
        }

        MensajeEstado = $"Designación guardada: Choferes ({chTexto}), Celadores ({ceTexto}), Colegios ({coTexto}).";
        return RedirectToPage(new { id, tab = "des" });
    }

    public IActionResult OnPostEjecutarAccion(string id, AccionHabilitacion accion, string? motivo)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab) || !PuedeMutarExpediente()) return Forbid();

        var usuario = User?.Identity?.Name ?? "operador.web";
        if (servicio.EjecutarAccion(id, accion, motivo, usuario))
        {
            var actualizado = servicio.ObtenerPorId(id);
            var estadoNuevo = actualizado is null
                ? string.Empty
                : $" · el expediente pasó a «{DetalleExpedienteUi.ObtenerPillEstado(actualizado.Estado).Texto}».";
            MensajeEstado = $"Acción ejecutada{estadoNuevo}";
        }
        else
        {
            MensajeEstado = "No se pudo ejecutar la transición solicitada para el estado actual.";
        }

        return RedirectToPage(new { id });
    }

    private bool CargarEstado(
        string id,
        string? tab,
        bool pend,
        string? q,
        string? nivel,
        List<string>? colegiosSeleccionadosOverride = null)
    {
        var item = servicio.ObtenerPorId(id);
        if (item is null)
        {
            return false;
        }

        Habilitacion = item;
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        PersonasDisponibles = padron.ListarPersonas(partido: partidoEfectivo);
        ColegiosDisponibles = padron.ListarColegios(partido: partidoEfectivo);

        TabActiva = NormalizarTab(tab);
        SoloPendientes = pend;
        BusquedaColegio = q?.Trim() ?? string.Empty;
        NivelColegio = string.IsNullOrWhiteSpace(nivel) ? "Todos" : nivel.Trim();

        GruposDocumentales = DetalleExpedienteUi.ConstruirGruposDocumentales(
            item.Checklist,
            SoloPendientes,
            out var presentados,
            out var pendientes,
            out var faltantes);

        CantidadPresentados = presentados;
        CantidadPendientes = pendientes;
        var totalDocs = Math.Max(1, item.Checklist.Count);
        PorcentajeChecklist = (int)Math.Round(presentados * 100.0 / totalDocs);
        TextoResumenChecklist = pendientes == 0
            ? "documentación completa"
            : pendientes == 1
                ? "falta 1 requisito"
                : $"faltan {pendientes} requisitos";
        FaltantesResumen = faltantes;

        PillEstado = DetalleExpedienteUi.ObtenerPillEstado(item.Estado);
        Stepper = DetalleExpedienteUi.ObtenerStepper(item.Estado);
        AccionesDisponibles = DetalleExpedienteUi.ObtenerAcciones(item.Estado, pendientes);
        RequiereAvisoPendientes = AccionesDisponibles.Any(a => a.Deshabilitada);
        PuedeEmitirCredencial = item.Estado == EstadoHabilitacion.HABILITADA;
        FechaIngreso = item.Auditoria.Count > 0 ? item.Auditoria[^1].Fecha : DateTimeOffset.UtcNow;

        ConductoresActuales = ResolverVinculos(item.ConductoresAsignados, TempData?.Peek("Conductor_" + id) as string);
        CeladoresActuales = ResolverVinculos(item.CeladoresAsignados, TempData?.Peek("Celador_" + id) as string);
        ColegiosActuales = colegiosSeleccionadosOverride is not null
            ? colegiosSeleccionadosOverride.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : ResolverVinculos(item.ColegiosAsignados, TempData?.Peek("Colegio_" + id) as string);

        BusquedaColegiosResultado = DetalleExpedienteUi.FiltrarYDepurarColegios(
            ColegiosDisponibles,
            BusquedaColegio,
            NivelColegio);

        return true;
    }

    private static IReadOnlyList<string> ResolverVinculos(IReadOnlyList<string>? persistidos, string? tempDataTexto)
    {
        if (persistidos is { Count: > 0 })
        {
            return persistidos;
        }

        if (string.IsNullOrWhiteSpace(tempDataTexto) || tempDataTexto.Equals("Sin asignar", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        return tempDataTexto
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizarTab(string? tab) => tab?.Trim().ToLowerInvariant() switch
    {
        "doc" or "documentacion" => "doc",
        "des" or "designacion" => "des",
        "uni" or "unidades" => "uni",
        "his" or "historial" => "his",
        _ => "resumen"
    };

    private bool PuedeMutarExpediente()
    {
        return ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesRevisar);
    }

    private bool EsSolicitudHtmx() => Request?.Headers.ContainsKey("HX-Request") == true;

    private void AgregarHeaderToast(string mensaje)
    {
        if (Response?.Headers is null) return;
        var payload = JsonSerializer.Serialize(new { mostrarToast = new { mensaje } });
        Response.Headers["HX-Trigger"] = payload;
    }

    public IActionResult OnPostEmitirResolucion(string id, string? numeroResolucion, string? motivo, IFormFile? archivoPdf)
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.EsContribuyente || !ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesResolver))
            return Forbid();

        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        string? pdfClave = null, pdfNombre = null, pdfSha = null, mensajeFirma = null;
        if (archivoPdf is { Length: > 0 })
        {
            if (archivoPdf.Length > ValidadorPdfResolucion.MaxTamanoBytes)
            {
                TempData["MensajeError"] = $"El archivo PDF supera el máximo permitido ({ValidadorPdfResolucion.MaxTamanoBytes / (1024 * 1024)} MB).";
                return RedirectToPage(new { id });
            }

            if (almacenamiento is null)
            {
                TempData["MensajeError"] = "El almacenamiento de resoluciones no está configurado.";
                return RedirectToPage(new { id });
            }

            try
            {
                using var ms = new MemoryStream((int)archivoPdf.Length);
                archivoPdf.CopyTo(ms);
                var contenido = ms.ToArray();
                var firma = EvaluarFirmaDigital(contenido);
                if (firma is { Aceptada: false })
                {
                    TempData["MensajeError"] = firma.Mensaje;
                    return RedirectToPage(new { id });
                }

                mensajeFirma = firma?.Mensaje;
                var guardado = almacenamiento.GuardarPdf(id, archivoPdf.FileName, contenido);
                pdfClave = guardado.Clave;
                pdfNombre = guardado.NombreArchivo;
                pdfSha = guardado.HashSha256;
            }
            catch (Exception ex)
            {
                TempData["MensajeError"] = ex.Message;
                return RedirectToPage(new { id });
            }
        }

        var usuario = User.Identity?.Name ?? "operador";
        if (!servicio.EmitirResolucionConPdf(id, numeroResolucion, pdfClave, pdfNombre, pdfSha, motivo, usuario))
        {
            TempData["MensajeError"] = "No se pudo emitir la resolución en el estado actual.";
            return RedirectToPage(new { id });
        }

        if (!string.IsNullOrWhiteSpace(mensajeFirma)) TempData["Mensaje"] = mensajeFirma;
        return RedirectToPage("/Habilitaciones/Constancia", new { id, emitida = true });
    }

    public IActionResult OnPostSubirResolucionPdf(string id, string? numeroResolucion, IFormFile? archivoPdf)
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.EsContribuyente || !ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesRevisar))
            return Forbid();

        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        if (archivoPdf is null || archivoPdf.Length == 0)
        {
            TempData["MensajeError"] = "Seleccioná un archivo PDF de resolución para subir.";
            return RedirectToPage(new { id });
        }

        if (almacenamiento is null)
        {
            TempData["MensajeError"] = "El almacenamiento de resoluciones no está configurado.";
            return RedirectToPage(new { id });
        }

        try
        {
            using var ms = new MemoryStream();
            archivoPdf.CopyTo(ms);
            var contenido = ms.ToArray();
            var firma = EvaluarFirmaDigital(contenido);
            if (firma is { Aceptada: false })
            {
                TempData["MensajeError"] = firma.Mensaje;
                return RedirectToPage(new { id });
            }

            var guardado = almacenamiento.GuardarPdf(id, archivoPdf.FileName, contenido);
            var usuario = User.Identity?.Name ?? "operador";
            servicio.AdjuntarResolucionPdf(id, numeroResolucion, guardado.Clave, guardado.NombreArchivo, guardado.HashSha256, usuario);
            TempData["Mensaje"] = firma is null
                ? $"PDF '{guardado.NombreArchivo}' cargado correctamente."
                : $"PDF '{guardado.NombreArchivo}' cargado. {firma.Mensaje}";
        }
        catch (Exception ex)
        {
            TempData["MensajeError"] = ex.Message;
        }

        return RedirectToPage(new { id });
    }

    /// <summary>
    /// Valida la firma digital del funcionario (Ley 25.506) antes de guardar el PDF.
    /// Un PDF con la firma rota o modificado después de firmar se rechaza siempre;
    /// uno sin firma se rechaza solo si FIRMA_DIGITAL_EXIGIR=true.
    /// </summary>
    private DecisionCargaResolucion? EvaluarFirmaDigital(byte[] contenido) =>
        validadorFirma?.EvaluarParaCarga(contenido);

    public IActionResult OnGetDescargarResolucion(string id)
    {
        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        if (string.IsNullOrWhiteSpace(hab.ResolucionPdfClave) || almacenamiento is null)
            return NotFound("No hay un PDF de resolución cargado para este expediente.");

        var bytes = almacenamiento.ObtenerPdf(hab.ResolucionPdfClave);
        if (bytes is null) return NotFound("No se encontró el archivo PDF en el almacenamiento.");

        var nombre = string.IsNullOrWhiteSpace(hab.ResolucionPdfNombre) ? $"resolucion-{hab.Id}.pdf" : hab.ResolucionPdfNombre;
        return File(bytes, "application/pdf", nombre);
    }

    public IActionResult OnPostEnviarResolucion(string id)
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (ctx.EsContribuyente || !ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesRevisar))
            return Forbid();

        var hab = servicio.ObtenerPorId(id);
        if (hab is null) return NotFound();
        if (!ServicioAutorizacion.PuedeVerHabilitacion(User, hab)) return Forbid();

        byte[]? pdfBytes = null;
        if (!string.IsNullOrWhiteSpace(hab.ResolucionPdfClave) && almacenamiento is not null)
        {
            pdfBytes = almacenamiento.ObtenerPdf(hab.ResolucionPdfClave);
        }

        var eval = CredencialHabilitacionUi.Evaluar(hab);
        var scheme = string.IsNullOrWhiteSpace(Request?.Scheme) ? "https" : Request.Scheme;
        var host = Request?.Host.HasValue == true ? Request.Host.Value : "transporte.lanus.gob.ar";
        var urlVerif = $"{scheme}://{host}/Verificar/{eval.CodigoVerificacion}";

        var res = notificacion is not null
            ? notificacion.EnviarResolucion(hab, urlVerif, pdfBytes, hab.ResolucionPdfNombre)
            : new ResultadoEnvioResolucion(false, "Portal /MiHabilitacion", $"Resolución disponible en /MiHabilitacion para {hab.CorreoElectronico}.");

        var usuario = User.Identity?.Name ?? "operador";
        servicio.RegistrarEnvioResolucion(id, hab.CorreoElectronico, res.Canal, usuario);
        TempData["Mensaje"] = res.Mensaje;
        return RedirectToPage(new { id });
    }
}
