namespace TransporteEscolar.Web.Security.FirmaDigital;

/// <summary>
/// Resultado de validar la firma digital (Ley 25.506) de un PDF de resolución.
/// </summary>
public enum EstadoFirmaPdf
{
    /// <summary>Firma correcta, documento sin cambios, cadena hasta la AC Raíz y certificado no revocado.</summary>
    Valida,

    /// <summary>Firma correcta y cadena confiable, pero no se pudo consultar la revocación (OCSP/CRL).</summary>
    ValidaSinRevocacion,

    /// <summary>El certificado no llega a una AC Raíz configurada como confiable.</summary>
    NoConfiable,

    /// <summary>Firma rota, documento modificado después de firmar o certificado revocado.</summary>
    Invalida,

    /// <summary>El PDF no tiene firma digital.</summary>
    SinFirma,

    /// <summary>No se pudo leer el PDF o la firma.</summary>
    Error
}

public enum EstadoRevocacion
{
    Vigente,
    Revocado,
    NoVerificado
}

public sealed record ConsultaRevocacion(EstadoRevocacion Estado, DateTimeOffset? FechaRevocacion, string Detalle);

public sealed record FirmaPdfDetalle(
    EstadoFirmaPdf Estado,
    string Mensaje,
    string Firmante,
    string? Cuil,
    string? Cargo,
    string? Organizacion,
    string? Certificador,
    DateTimeOffset? FechaFirma,
    bool FechaPorSelloDeTiempo,
    EstadoRevocacion Revocacion,
    bool CubreTodoElDocumento,
    bool? FirmanteAutorizado);

public sealed record ResultadoFirmaPdf(
    EstadoFirmaPdf Estado,
    string Mensaje,
    bool DocumentoIntegro,
    IReadOnlyList<FirmaPdfDetalle> Firmas,
    string Sha256,
    DateTimeOffset ValidadoEnUtc)
{
    public bool EsValida => Estado is EstadoFirmaPdf.Valida or EstadoFirmaPdf.ValidaSinRevocacion;

    public FirmaPdfDetalle? FirmaPrincipal => Firmas.Count > 0 ? Firmas[^1] : null;
}

/// <summary>
/// Decisión sobre si un PDF puede cargarse como resolución.
/// </summary>
public sealed record DecisionCargaResolucion(bool Aceptada, string Mensaje, ResultadoFirmaPdf Resultado);
