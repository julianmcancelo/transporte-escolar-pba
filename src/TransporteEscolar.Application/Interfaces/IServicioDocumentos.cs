namespace TransporteEscolar.Application.Interfaces;

public sealed record SolicitudCargaDocumento(
    Guid HabilitacionId,
    string NombreArchivo,
    string TipoContenido,
    Stream Contenido);

public sealed record ResultadoCargaDocumento(
    string RutaAlmacenamiento,
    string HashSha256);

/// <summary>
/// Servicio externo para almacenamiento y verificación de integridad de documentos.
/// </summary>
public interface IServicioDocumentos
{
    Task<ResultadoCargaDocumento> CargarAsync(SolicitudCargaDocumento solicitud, CancellationToken ct = default);
    Task<Stream> DescargarAsync(string rutaAlmacenamiento, CancellationToken ct = default);
}
