namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Entidad de dominio que representa un documento respaldatorio del trámite (Anexo I, art. 4).
/// </summary>
public sealed class Documento
{
    public Guid Id { get; }
    public TipoDocumento Tipo { get; }
    public string NombreArchivo { get; }
    public string ReferenciaAlmacenamiento { get; }
    public DateTimeOffset FechaCargaUtc { get; }

    public Documento(
        Guid id,
        TipoDocumento tipo,
        string nombreArchivo,
        string referenciaAlmacenamiento,
        DateTimeOffset fechaCargaUtc)
    {
        if (string.IsNullOrWhiteSpace(nombreArchivo))
        {
            throw new ReglasDominioException(
                "DOCUMENTO_NOMBRE_INVALIDO",
                "El nombre del archivo del documento es obligatorio.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        if (string.IsNullOrWhiteSpace(referenciaAlmacenamiento))
        {
            throw new ReglasDominioException(
                "DOCUMENTO_REFERENCIA_INVALIDA",
                "La referencia de almacenamiento del documento es obligatoria.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Tipo = tipo;
        NombreArchivo = nombreArchivo.Trim();
        ReferenciaAlmacenamiento = referenciaAlmacenamiento.Trim();
        FechaCargaUtc = fechaCargaUtc;
    }
}
