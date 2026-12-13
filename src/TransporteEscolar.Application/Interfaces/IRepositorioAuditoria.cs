using TransporteEscolar.Application.Habilitaciones;

namespace TransporteEscolar.Application.Interfaces;

/// <summary>
/// Repositorio segregado para el registro y consulta de auditoría de transiciones.
/// </summary>
public interface IRepositorioAuditoria
{
    Task RegistrarAsync(RegistroAuditoria registro, CancellationToken ct = default);
    Task<IReadOnlyList<RegistroAuditoria>> ListarPorHabilitacionAsync(Guid habilitacionId, CancellationToken ct = default);
}
