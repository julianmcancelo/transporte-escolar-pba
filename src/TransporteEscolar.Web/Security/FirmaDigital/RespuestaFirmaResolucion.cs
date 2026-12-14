namespace TransporteEscolar.Web.Security.FirmaDigital;

/// <summary>
/// Respuesta de GET /api/v1/habilitaciones/{id}/resolucion-firma para la app Mi Habilitación.
/// </summary>
public sealed record RespuestaFirmaResolucion(
    string Estado,
    bool EsValida,
    string Mensaje,
    bool DocumentoIntegro,
    string Sha256,
    DateTimeOffset ValidadoEnUtc,
    IReadOnlyList<RespuestaFirmante> Firmas)
{
    public static RespuestaFirmaResolucion Desde(ResultadoFirmaPdf r) => new(
        r.Estado.ToString(),
        r.EsValida,
        r.Mensaje,
        r.DocumentoIntegro,
        r.Sha256,
        r.ValidadoEnUtc,
        r.Firmas.Select(f => new RespuestaFirmante(
            f.Estado.ToString(),
            f.Mensaje,
            f.Firmante,
            f.Cargo,
            f.Organizacion,
            f.Certificador,
            f.FechaFirma,
            f.FechaPorSelloDeTiempo,
            f.Revocacion.ToString(),
            f.FirmanteAutorizado)).ToList());
}

/// <summary>Datos públicos del firmante. El CUIL no se expone.</summary>
public sealed record RespuestaFirmante(
    string Estado,
    string Mensaje,
    string Firmante,
    string? Cargo,
    string? Organizacion,
    string? Certificador,
    DateTimeOffset? FechaFirma,
    bool FechaPorSelloDeTiempo,
    string Revocacion,
    bool? FirmanteAutorizado);
