namespace TransporteEscolar.Domain.Habilitaciones;

public enum EstadoHabilitacion
{
    BORRADOR,
    PRESENTADA,
    EN_REVISION,
    OBSERVADA,
    RECHAZADA,
    DESISTIDA,
    DICTAMEN_FAVORABLE,
    RESOLUCION_EMITIDA,
    HABILITADA,
    SUSPENDIDA,
    VENCIDA,
    FINALIZADA
}

public enum AccionHabilitacion
{
    Presentar,
    TomarRevision,
    Observar,
    Rechazar,
    Desistir,
    DictamenFavorable,
    EmitirResolucion,
    Notificar,
    Suspender,
    Reactivar,
    Vencer,
    Finalizar
}

public enum TipoTitular
{
    PersonaFisica,
    PersonaJuridica
}

public enum AlcanceServicio
{
    Comunal,
    Intercomunal
}

public enum TipoTramite
{
    Nueva,
    Renovacion
}

/// <summary>
/// Documentos obligatorios según Anexo I, art. 4, incisos a) a m).
/// </summary>
public enum TipoDocumento
{
    DniOEstatutos,          // a)
    DomicilioYCorreo,       // b)
    LibreDeudaAlimentaria,  // c) Ley 13.074
    TituloYDdjjRadicacion,  // d)
    PolizaYConstanciaPago,  // e)
    NominaConductores,      // f)
    Tasas,                  // g)
    VtvTransportePasajeros, // h)
    CertificadoDesinfeccion,// i)
    NominaCeladores,        // j)
    FormularioSolicitud,    // k)
    ConstanciaAfip,         // l)
    CumplimientoImpositivo  // m)
}
