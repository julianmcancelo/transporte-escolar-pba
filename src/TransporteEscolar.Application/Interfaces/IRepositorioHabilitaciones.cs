using TransporteEscolar.Application.Habilitaciones;

namespace TransporteEscolar.Application.Interfaces;

/// <summary>
/// Repositorio para la gestión de persistencia de habilitaciones.
/// </summary>
public interface IRepositorioHabilitaciones
{
    Task<Habilitacion?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);
    Task<Habilitacion?> ObtenerPorIdentificadorAsync(string identificador, CancellationToken ct = default);
    Task AgregarAsync(Habilitacion habilitacion, CancellationToken ct = default);
    Task GuardarCambiosAsync(CancellationToken ct = default);
}
