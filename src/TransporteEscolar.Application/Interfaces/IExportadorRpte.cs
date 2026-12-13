using TransporteEscolar.Application.Habilitaciones;

namespace TransporteEscolar.Application.Interfaces;

/// <summary>
/// Exportador del Registro Provincial de Transporte Escolar (RPTE).
/// </summary>
public interface IExportadorRpte
{
    Task<byte[]> ExportarRegistroAsync(IReadOnlyList<Habilitacion> habilitaciones, CancellationToken ct = default);
}
