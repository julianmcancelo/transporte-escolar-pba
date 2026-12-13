using TransporteEscolar.Application.Interfaces;
using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Application.Habilitaciones;

public sealed record CargarDocumentoSolicitud(
    Guid HabilitacionId,
    TipoDocumento Tipo,
    string NombreArchivo,
    string TipoContenido,
    Stream Contenido);

public sealed record CargarDocumentoResultado(
    Guid DocumentoId,
    TipoDocumento Tipo,
    string RutaAlmacenamiento,
    string HashSha256);

public sealed class CargarDocumentoCasoUso(
    IRepositorioHabilitaciones repositorio,
    IServicioDocumentos servicioDocumentos)
{
    public async Task<CargarDocumentoResultado> EjecutarAsync(
        CargarDocumentoSolicitud solicitud,
        CancellationToken ct = default)
    {
        var habilitacion = await repositorio.ObtenerPorIdAsync(solicitud.HabilitacionId, ct)
            ?? throw new ReglasDominioException(
                "HABILITACION_NO_ENCONTRADA",
                $"No se encontró la habilitación {solicitud.HabilitacionId}.",
                "Res. 122/2018");

        if (TransicionEstado.EsTerminal(habilitacion.Estado))
        {
            throw new ReglasDominioException(
                "ESTADO_TERMINAL",
                "No se pueden cargar documentos en una habilitación en estado terminal.",
                "Res. 122/2018");
        }

        var resultadoCarga = await servicioDocumentos.CargarAsync(
            new SolicitudCargaDocumento(
                habilitacion.Id,
                solicitud.NombreArchivo,
                solicitud.TipoContenido,
                solicitud.Contenido),
            ct);

        var documento = new DocumentoHabilitacion
        {
            Id = Guid.NewGuid(),
            HabilitacionId = habilitacion.Id,
            Tipo = solicitud.Tipo,
            NombreArchivo = solicitud.NombreArchivo.Trim(),
            RutaAlmacenamiento = resultadoCarga.RutaAlmacenamiento,
            HashSha256 = resultadoCarga.HashSha256,
            FechaCarga = DateTimeOffset.UtcNow
        };

        habilitacion.Documentos.Add(documento);
        await repositorio.GuardarCambiosAsync(ct);

        return new CargarDocumentoResultado(
            documento.Id,
            documento.Tipo,
            documento.RutaAlmacenamiento,
            documento.HashSha256);
    }
}
