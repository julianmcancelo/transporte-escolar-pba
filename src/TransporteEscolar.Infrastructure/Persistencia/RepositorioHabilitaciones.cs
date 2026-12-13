using Microsoft.EntityFrameworkCore;
using TransporteEscolar.Application.Habilitaciones;
using TransporteEscolar.Application.Interfaces;

namespace TransporteEscolar.Infrastructure.Persistencia;

public sealed class RepositorioHabilitaciones(AppDbContext dbContext) : IRepositorioHabilitaciones
{
    public Task<Habilitacion?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Habilitaciones
            .Include(h => h.Vehiculos)
            .Include(h => h.Documentos)
            .FirstOrDefaultAsync(h => h.Id == id, ct);

    public Task<Habilitacion?> ObtenerPorIdentificadorAsync(string identificador, CancellationToken ct = default) =>
        dbContext.Habilitaciones
            .Include(h => h.Vehiculos)
            .Include(h => h.Documentos)
            .FirstOrDefaultAsync(h => h.Identificador == identificador, ct);

    public async Task AgregarAsync(Habilitacion habilitacion, CancellationToken ct = default) =>
        await dbContext.Habilitaciones.AddAsync(habilitacion, ct);

    public Task GuardarCambiosAsync(CancellationToken ct = default) =>
        dbContext.SaveChangesAsync(ct);
}
