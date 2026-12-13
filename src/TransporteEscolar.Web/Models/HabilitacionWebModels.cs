using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Web.Models;

public sealed record HabilitacionResumenDto(
    string Id,
    string NumeroExpediente,
    TipoTramite TipoTramite,
    string TitularNombre,
    string CuitCuil,
    TipoTitular TipoTitular,
    AlcanceServicio Alcance,
    EstadoHabilitacion Estado,
    int CantidadUnidades,
    DateOnly? VencimientoHabilitacion,
    DateTimeOffset UltimaActualizacion);

public sealed record UnidadVehiculoDto(
    string Dominio,
    string MarcaModelo,
    int AnioFabricacion,
    int CapacidadAsientos,
    DateOnly VencimientoVtv,
    DateOnly VencimientoPoliza,
    bool Apta);

public sealed record DocumentoChecklistDto(
    TipoDocumento Tipo,
    string Inciso,
    string Descripcion,
    bool Presentado,
    string? Observacion);

public sealed record RegistroAuditoriaDto(
    DateTimeOffset Fecha,
    string Usuario,
    string Accion,
    string Detalle);

public sealed record HabilitacionDetalleDto(
    string Id,
    string NumeroExpediente,
    TipoTramite TipoTramite,
    string TitularNombre,
    string CuitCuil,
    string DomicilioLegal,
    string CorreoElectronico,
    TipoTitular TipoTitular,
    AlcanceServicio Alcance,
    string? Partido,
    string? Convenio,
    DateOnly? FechaInicioCiclo,
    DateOnly? FechaFinCiclo,
    EstadoHabilitacion Estado,
    DateOnly? VencimientoHabilitacion,
    IReadOnlyList<UnidadVehiculoDto> Unidades,
    IReadOnlyList<DocumentoChecklistDto> Checklist,
    IReadOnlyList<RegistroAuditoriaDto> Auditoria,
    IReadOnlyList<string>? ConductoresAsignados = null,
    IReadOnlyList<string>? CeladoresAsignados = null,
    IReadOnlyList<string>? ColegiosAsignados = null,
    string? NumeroLicencia = null,
    DateTimeOffset? FechaEmisionCredencial = null,
    string? NumeroResolucion = null,
    string? ResolucionPdfClave = null,
    string? ResolucionPdfNombre = null,
    string? ResolucionPdfSha256 = null,
    DateTimeOffset? ResolucionEnviadaEn = null);

public sealed record DashboardResumenDto(
    int TotalHabilitaciones,
    int EnTramite,
    int Observadas,
    int Habilitadas,
    int ProximasAVencer,
    IReadOnlyList<EmbudoEstadoDto> Embudo,
    IReadOnlyList<AlertaDashboardDto> Alertas);

public sealed record EmbudoEstadoDto(
    EstadoHabilitacion Estado,
    string Etiqueta,
    int Cantidad,
    int Porcentaje);

public sealed record AlertaDashboardDto(
    string Nivel,
    string Titulo,
    string Descripcion,
    string? HabilitacionId);

public sealed record InsigniaEstado(
    string Texto,
    string Simbolo,
    string ClasesCss);

public static class EstadoHabilitacionUi
{
    public static InsigniaEstado ObtenerInsignia(EstadoHabilitacion estado) => estado switch
    {
        EstadoHabilitacion.BORRADOR => new("Borrador", "○", "bg-slate-100 text-slate-800 border-slate-400"),
        EstadoHabilitacion.PRESENTADA => new("Presentada", "●", "bg-blue-50 text-blue-900 border-blue-400"),
        EstadoHabilitacion.EN_REVISION => new("En revisión", "◐", "bg-indigo-50 text-indigo-900 border-indigo-400"),
        EstadoHabilitacion.OBSERVADA => new("Observada", "▲", "bg-amber-50 text-amber-900 border-amber-500"),
        EstadoHabilitacion.RECHAZADA => new("Rechazada", "✕", "bg-red-50 text-red-900 border-red-500"),
        EstadoHabilitacion.DESISTIDA => new("Desistida", "—", "bg-slate-200 text-slate-800 border-slate-500"),
        EstadoHabilitacion.DICTAMEN_FAVORABLE => new("Dictamen favorable", "◆", "bg-teal-50 text-teal-900 border-teal-500"),
        EstadoHabilitacion.RESOLUCION_EMITIDA => new("Resolución emitida", "■", "bg-cyan-50 text-cyan-900 border-cyan-500"),
        EstadoHabilitacion.HABILITADA => new("Habilitada", "✓", "bg-emerald-50 text-emerald-900 border-emerald-600"),
        EstadoHabilitacion.SUSPENDIDA => new("Suspendida", "‖", "bg-orange-50 text-orange-900 border-orange-500"),
        EstadoHabilitacion.VENCIDA => new("Vencida", "!", "bg-rose-50 text-rose-900 border-rose-500"),
        EstadoHabilitacion.FINALIZADA => new("Finalizada", "□", "bg-slate-100 text-slate-900 border-slate-500"),
        _ => new(estado.ToString(), "•", "bg-slate-100 text-slate-800 border-slate-400")
    };

    public static IReadOnlyList<(AccionHabilitacion Accion, string Etiqueta, string EstiloBtn)> ObtenerAccionesDisponibles(EstadoHabilitacion estado) => estado switch
    {
        EstadoHabilitacion.BORRADOR =>
        [
            (AccionHabilitacion.Presentar, "Presentar trámite", "bg-blue-800 hover:bg-blue-900 text-white")
        ],
        EstadoHabilitacion.PRESENTADA =>
        [
            (AccionHabilitacion.TomarRevision, "Tomar en revisión", "bg-blue-800 hover:bg-blue-900 text-white"),
            (AccionHabilitacion.Desistir, "Registrar desistimiento", "bg-slate-700 hover:bg-slate-800 text-white")
        ],
        EstadoHabilitacion.EN_REVISION =>
        [
            (AccionHabilitacion.DictamenFavorable, "Emitir dictamen favorable", "bg-emerald-800 hover:bg-emerald-900 text-white"),
            (AccionHabilitacion.Observar, "Observar expediente", "bg-amber-700 hover:bg-amber-800 text-white"),
            (AccionHabilitacion.Rechazar, "Rechazar solicitud", "bg-red-800 hover:bg-red-900 text-white")
        ],
        EstadoHabilitacion.OBSERVADA =>
        [
            (AccionHabilitacion.TomarRevision, "Reanudar revisión", "bg-blue-800 hover:bg-blue-900 text-white"),
            (AccionHabilitacion.Desistir, "Registrar desistimiento", "bg-slate-700 hover:bg-slate-800 text-white")
        ],
        EstadoHabilitacion.DICTAMEN_FAVORABLE =>
        [
            (AccionHabilitacion.EmitirResolucion, "Emitir resolución", "bg-blue-800 hover:bg-blue-900 text-white")
        ],
        EstadoHabilitacion.RESOLUCION_EMITIDA =>
        [
            (AccionHabilitacion.Notificar, "Notificar y habilitar", "bg-emerald-800 hover:bg-emerald-900 text-white")
        ],
        EstadoHabilitacion.HABILITADA =>
        [
            (AccionHabilitacion.Suspender, "Suspender habilitación", "bg-amber-700 hover:bg-amber-800 text-white"),
            (AccionHabilitacion.Finalizar, "Finalizar vigencia", "bg-slate-700 hover:bg-slate-800 text-white")
        ],
        EstadoHabilitacion.SUSPENDIDA =>
        [
            (AccionHabilitacion.Reactivar, "Reactivar habilitación", "bg-emerald-800 hover:bg-emerald-900 text-white"),
            (AccionHabilitacion.Finalizar, "Finalizar vigencia", "bg-slate-700 hover:bg-slate-800 text-white")
        ],
        _ => []
    };
}
