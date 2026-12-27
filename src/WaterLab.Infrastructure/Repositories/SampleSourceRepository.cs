using Microsoft.EntityFrameworkCore;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;

namespace WaterLab.Infrastructure.Repositories;

public class SampleSourceRepository : ISampleSourceRepository
{
    private readonly AppDbContext _context;

    public SampleSourceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SampleSource?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.SampleSources
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SampleSource>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SampleSources
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(SampleSource source, CancellationToken cancellationToken = default)
    {
        await _context.SampleSources.AddAsync(source, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SampleSource source, CancellationToken cancellationToken = default)
    {
        _context.SampleSources.Update(source);
        await _context.SaveChangesAsync(cancellationToken);
    }
}