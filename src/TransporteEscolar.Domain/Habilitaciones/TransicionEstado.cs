namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Máquina de estados canónica de la habilitación (Res. 122/2018).
/// </summary>
public static class TransicionEstado
{
    private static readonly Dictionary<(EstadoHabilitacion, AccionHabilitacion), EstadoHabilitacion> Tabla = new()
    {
        [(EstadoHabilitacion.BORRADOR, AccionHabilitacion.Presentar)] = EstadoHabilitacion.PRESENTADA,
        [(EstadoHabilitacion.BORRADOR, AccionHabilitacion.Desistir)] = EstadoHabilitacion.DESISTIDA,
        [(EstadoHabilitacion.PRESENTADA, AccionHabilitacion.TomarRevision)] = EstadoHabilitacion.EN_REVISION,
        [(EstadoHabilitacion.PRESENTADA, AccionHabilitacion.Observar)] = EstadoHabilitacion.OBSERVADA,
        [(EstadoHabilitacion.EN_REVISION, AccionHabilitacion.Observar)] = EstadoHabilitacion.OBSERVADA,
        [(EstadoHabilitacion.OBSERVADA, AccionHabilitacion.Presentar)] = EstadoHabilitacion.PRESENTADA,
        [(EstadoHabilitacion.EN_REVISION, AccionHabilitacion.Rechazar)] = EstadoHabilitacion.RECHAZADA,
        [(EstadoHabilitacion.EN_REVISION, AccionHabilitacion.DictamenFavorable)] = EstadoHabilitacion.DICTAMEN_FAVORABLE,
        [(EstadoHabilitacion.DICTAMEN_FAVORABLE, AccionHabilitacion.EmitirResolucion)] = EstadoHabilitacion.RESOLUCION_EMITIDA,
        [(EstadoHabilitacion.RESOLUCION_EMITIDA, AccionHabilitacion.Notificar)] = EstadoHabilitacion.HABILITADA,
        [(EstadoHabilitacion.HABILITADA, AccionHabilitacion.Suspender)] = EstadoHabilitacion.SUSPENDIDA,
        [(EstadoHabilitacion.SUSPENDIDA, AccionHabilitacion.Reactivar)] = EstadoHabilitacion.HABILITADA,
        [(EstadoHabilitacion.HABILITADA, AccionHabilitacion.Vencer)] = EstadoHabilitacion.VENCIDA,
        [(EstadoHabilitacion.HABILITADA, AccionHabilitacion.Finalizar)] = EstadoHabilitacion.FINALIZADA,
        [(EstadoHabilitacion.VENCIDA, AccionHabilitacion.Finalizar)] = EstadoHabilitacion.FINALIZADA,
    };

    public static bool EsTerminal(EstadoHabilitacion estado) =>
        estado is EstadoHabilitacion.RECHAZADA or EstadoHabilitacion.DESISTIDA or EstadoHabilitacion.FINALIZADA;

    public static EstadoHabilitacion Aplicar(EstadoHabilitacion actual, AccionHabilitacion accion)
    {
        if (EsTerminal(actual))
        {
            throw new ReglasDominioException(
                "ESTADO_TERMINAL",
                $"El trámite en estado {actual} es terminal y no admite transiciones.",
                "Res. 122/2018 - Flujo de trámite");
        }

        if (!Tabla.TryGetValue((actual, accion), out var siguiente))
        {
            throw new ReglasDominioException(
                "TRANSICION_INVALIDA",
                $"No se permite la acción {accion} desde el estado {actual}.",
                "Res. 122/2018 - Flujo de trámite");
        }

        return siguiente;
    }
}
