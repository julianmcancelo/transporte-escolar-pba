using TransporteEscolar.Application.Interfaces;
using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Application.Habilitaciones;

public sealed record EjecutarTransicionSolicitud(
    Guid HabilitacionId,
    AccionHabilitacion Accion,
    int VersionEsperada,
    string Usuario,
    string? Observacion = null);

public sealed record EjecutarTransicionResultado(
    Guid HabilitacionId,
    EstadoHabilitacion EstadoAnterior,
    EstadoHabilitacion EstadoNuevo,
    int VersionNueva);

public sealed class EjecutarTransicionCasoUso(
    IRepositorioHabilitaciones repositorioHabilitaciones,
    IRepositorioAuditoria repositorioAuditoria)
{
    public async Task<EjecutarTransicionResultado> EjecutarAsync(
        EjecutarTransicionSolicitud solicitud,
        CancellationToken ct = default)
    {
        var habilitacion = await repositorioHabilitaciones.ObtenerPorIdAsync(solicitud.HabilitacionId, ct)
            ?? throw new ReglasDominioException(
                "HABILITACION_NO_ENCONTRADA",
                $"No se encontró la habilitación {solicitud.HabilitacionId}.",
                "Res. 122/2018");

        if (habilitacion.Version != solicitud.VersionEsperada)
        {
            throw new ReglasDominioException(
                "CONCURRENCIA_CONFLICTO",
                $"La habilitación fue modificada concurrentemente. Versión esperada: {solicitud.VersionEsperada}, actual: {habilitacion.Version}.",
                "Control de concurrencia optimista");
        }

        if (solicitud.Accion == AccionHabilitacion.Presentar)
        {
            ReglasPresentacion.ValidarParaPresentar(
                habilitacion.Documentos.Select(d => d.Tipo),
                habilitacion.Vehiculos.Count);
        }

        var estadoAnterior = habilitacion.Estado;
        var estadoNuevo = TransicionEstado.Aplicar(estadoAnterior, solicitud.Accion);

        habilitacion.Estado = estadoNuevo;
        habilitacion.Version += 1;

        var registroAuditoria = new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            HabilitacionId = habilitacion.Id,
            EstadoAnterior = estadoAnterior,
            EstadoNuevo = estadoNuevo,
            Accion = solicitud.Accion,
            Usuario = string.IsNullOrWhiteSpace(solicitud.Usuario) ? "sistema" : solicitud.Usuario.Trim(),
            Observacion = solicitud.Observacion?.Trim(),
            FechaUtc = DateTimeOffset.UtcNow
        };

        await repositorioAuditoria.RegistrarAsync(registroAuditoria, ct);
        await repositorioHabilitaciones.GuardarCambiosAsync(ct);

        return new EjecutarTransicionResultado(
            habilitacion.Id,
            estadoAnterior,
            estadoNuevo,
            habilitacion.Version);
    }
}
