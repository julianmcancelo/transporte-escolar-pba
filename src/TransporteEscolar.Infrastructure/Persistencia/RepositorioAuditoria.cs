using Microsoft.EntityFrameworkCore;
using TransporteEscolar.Application.Habilitaciones;
using TransporteEscolar.Application.Interfaces;

namespace TransporteEscolar.Infrastructure.Persistencia;

public sealed class RepositorioAuditoria(AppDbContext dbContext) : IRepositorioAuditoria
{
    public async Task RegistrarAsync(RegistroAuditoria registro, CancellationToken ct = default) =>
        await dbContext.RegistrosAuditoria.AddAsync(registro, ct);

    public async Task<IReadOnlyList<RegistroAuditoria>> ListarPorHabilitacionAsync(
        Guid habilitacionId,
        CancellationToken ct = default) =>
        await dbContext.RegistrosAuditoria
            .AsNoTracking()
            .Where(r => r.HabilitacionId == habilitacionId)
            .OrderByDescending(r => r.FechaUtc)
            .ToListAsync(ct);
}
