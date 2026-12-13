using TransporteEscolar.Application.Interfaces;
using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Application.Habilitaciones;

public sealed record AgregarVehiculoSolicitud(
    Guid HabilitacionId,
    string Dominio,
    int Asientos,
    int AnioInscripcion,
    int AnioEvaluacion,
    bool EsRenovacionComunalConExcepcion = false);

public sealed record AgregarVehiculoResultado(
    Guid VehiculoId,
    string Dominio,
    int CantidadTotalVehiculos);

public sealed class AgregarVehiculoCasoUso(IRepositorioHabilitaciones repositorio)
{
    public async Task<AgregarVehiculoResultado> EjecutarAsync(
        AgregarVehiculoSolicitud solicitud,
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
                "No se pueden agregar vehículos a una habilitación en estado terminal.",
                "Res. 122/2018");
        }

        ReglasVehiculo.ValidarCupo(habilitacion.TipoTitular, habilitacion.Vehiculos.Count);
        ReglasVehiculo.ValidarDatosBasicos(solicitud.Dominio, solicitud.Asientos, solicitud.AnioInscripcion);
        ReglasVehiculo.ValidarAntiguedad(
            solicitud.AnioInscripcion,
            solicitud.AnioEvaluacion,
            solicitud.EsRenovacionComunalConExcepcion);

        var dominioNormalizado = solicitud.Dominio.Trim().ToUpperInvariant();
        if (habilitacion.Vehiculos.Any(v => v.Dominio.Equals(dominioNormalizado, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ReglasDominioException(
                "DOMINIO_DUPLICADO",
                $"El vehículo con dominio {dominioNormalizado} ya está registrado en esta habilitación.",
                "Res. 122/2018");
        }

        var vehiculo = new Vehiculo
        {
            Id = Guid.NewGuid(),
            HabilitacionId = habilitacion.Id,
            Dominio = dominioNormalizado,
            Asientos = solicitud.Asientos,
            AnioInscripcion = solicitud.AnioInscripcion,
            EsRenovacionComunalConExcepcion = solicitud.EsRenovacionComunalConExcepcion
        };

        habilitacion.Vehiculos.Add(vehiculo);
        await repositorio.GuardarCambiosAsync(ct);

        return new AgregarVehiculoResultado(
            vehiculo.Id,
            vehiculo.Dominio,
            habilitacion.Vehiculos.Count);
    }
}
