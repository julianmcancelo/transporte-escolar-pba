using TransporteEscolar.Application.Interfaces;
using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Application.Habilitaciones;

public sealed record CrearHabilitacionSolicitud(
    string CodigoPartido,
    TipoTitular TipoTitular,
    AlcanceServicio Alcance,
    string NombreTitular,
    string CuitDni,
    string NumeroExpediente,
    string TipoTramite = "Nueva");

public sealed record CrearHabilitacionResultado(
    Guid Id,
    string Identificador,
    EstadoHabilitacion Estado,
    int Version);

public sealed class CrearHabilitacionCasoUso(
    IRepositorioHabilitaciones repositorio,
    IGeneradorIdentificador generadorIdentificador)
{
    public async Task<CrearHabilitacionResultado> EjecutarAsync(
        CrearHabilitacionSolicitud solicitud,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(solicitud.NombreTitular))
        {
            throw new ReglasDominioException(
                "TITULAR_REQUERIDO",
                "El nombre o razón social del titular es obligatorio.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        if (string.IsNullOrWhiteSpace(solicitud.CuitDni))
        {
            throw new ReglasDominioException(
                "CUIT_DNI_REQUERIDO",
                "El CUIT o DNI del titular es obligatorio.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        var identificador = await generadorIdentificador.GenerarSiguienteAsync(solicitud.CodigoPartido, ct);

        var habilitacion = new Habilitacion
        {
            Id = Guid.NewGuid(),
            Identificador = identificador,
            NumeroExpediente = solicitud.NumeroExpediente.Trim(),
            TipoTramite = string.IsNullOrWhiteSpace(solicitud.TipoTramite) ? "Nueva" : solicitud.TipoTramite.Trim(),
            CodigoPartido = solicitud.CodigoPartido,
            TipoTitular = solicitud.TipoTitular,
            Alcance = solicitud.Alcance,
            NombreTitular = solicitud.NombreTitular.Trim(),
            CuitDni = solicitud.CuitDni.Trim(),
            Estado = EstadoHabilitacion.BORRADOR,
            Version = 1,
            FechaCreacion = DateTimeOffset.UtcNow
        };

        await repositorio.AgregarAsync(habilitacion, ct);
        await repositorio.GuardarCambiosAsync(ct);

        return new CrearHabilitacionResultado(
            habilitacion.Id,
            habilitacion.Identificador,
            habilitacion.Estado,
            habilitacion.Version);
    }
}
