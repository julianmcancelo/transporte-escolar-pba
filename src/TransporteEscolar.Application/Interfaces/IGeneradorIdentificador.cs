namespace TransporteEscolar.Application.Interfaces;

/// <summary>
/// Generador de identificadores únicos de habilitación (3 dígitos de partido + 4 correlativos).
/// </summary>
public interface IGeneradorIdentificador
{
    Task<string> GenerarSiguienteAsync(string codigoPartido, CancellationToken ct = default);
}
