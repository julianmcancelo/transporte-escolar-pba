namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Registro inmutable de auditoría para trazabilidad de cambios en la habilitación.
/// </summary>
public sealed class EventoAuditoria
{
    public Guid Id { get; }
    public string TipoEvento { get; }
    public EstadoHabilitacion? EstadoAnterior { get; }
    public EstadoHabilitacion EstadoNuevo { get; }
    public AccionHabilitacion? Accion { get; }
    public string UsuarioId { get; }
    public string? Detalle { get; }
    public DateTimeOffset FechaUtc { get; }

    public EventoAuditoria(
        Guid id,
        string tipoEvento,
        EstadoHabilitacion? estadoAnterior,
        EstadoHabilitacion estadoNuevo,
        AccionHabilitacion? accion,
        string usuarioId,
        string? detalle,
        DateTimeOffset fechaUtc)
    {
        if (string.IsNullOrWhiteSpace(tipoEvento))
        {
            throw new ArgumentException("El tipo de evento es obligatorio.", nameof(tipoEvento));
        }

        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TipoEvento = tipoEvento.Trim();
        EstadoAnterior = estadoAnterior;
        EstadoNuevo = estadoNuevo;
        Accion = accion;
        UsuarioId = usuarioId.Trim();
        Detalle = string.IsNullOrWhiteSpace(detalle) ? null : detalle.Trim();
        FechaUtc = fechaUtc;
    }
}
