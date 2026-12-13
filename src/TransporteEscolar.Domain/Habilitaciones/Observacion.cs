namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Entidad de dominio que representa una observación realizada sobre el trámite.
/// </summary>
public sealed class Observacion
{
    public Guid Id { get; }
    public string Motivo { get; }
    public string UsuarioId { get; }
    public DateTimeOffset FechaUtc { get; }

    public Observacion(Guid id, string motivo, string usuarioId, DateTimeOffset fechaUtc)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ReglasDominioException(
                "OBSERVACION_SIN_MOTIVO",
                "Debe indicar el motivo de la observación.",
                "Res. 122/2018 - Flujo de trámite");
        }

        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            throw new ReglasDominioException(
                "USUARIO_INVALIDO",
                "El identificador del usuario es obligatorio.",
                "Res. 122/2018 - Auditoría");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Motivo = motivo.Trim();
        UsuarioId = usuarioId.Trim();
        FechaUtc = fechaUtc;
    }
}
