using Microsoft.EntityFrameworkCore;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;

namespace WaterLab.Infrastructure.Repositories;

public class SampleRepository : ISampleRepository
{
    private readonly AppDbContext _context;

    public SampleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Sample?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Samples
            .Include(s => s.Source)
            .Include(s => s.TestResults)
                .ThenInclude(r => r.Parameter)
            .Include(s => s.Alerts)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<Sample?> GetByCodeAsync(string sampleCode, CancellationToken cancellationToken = default)
    {
        return await _context.Samples
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SampleCode == sampleCode, cancellationToken);
    }

    public async Task<IReadOnlyList<Sample>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Samples
            .AsNoTracking()
            .OrderByDescending(s => s.CollectionTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Sample>> GetByAnalystIdAsync(int analystId, CancellationToken cancellationToken = default)
    {
        return await _context.Samples
            .AsNoTracking()
            .Where(s => s.AssignedAnalystId == analystId)
            .OrderByDescending(s => s.CollectionTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Sample>> GetByCollectorIdAsync(int collectorId, CancellationToken cancellationToken = default)
    {
        return await _context.Samples
            .AsNoTracking()
            .Where(s => s.CollectedById == collectorId)
            .OrderByDescending(s => s.CollectionTime)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> SampleCodeExistsAsync(string sampleCode, CancellationToken cancellationToken = default)
    {
        return await _context.Samples
            .AnyAsync(s => s.SampleCode == sampleCode, cancellationToken);
    }

    public async Task<IReadOnlyList<Sample>> SearchAsync(string? query, CancellationToken cancellationToken = default)
    {
        var samples = _context.Samples
            .AsNoTracking()
            .Include(s => s.Source)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            samples = samples.Where(s =>
                s.SampleCode.Contains(term) ||
                (s.Source != null && s.Source.Name.Contains(term)));
        }

        return await samples
            .OrderByDescending(s => s.CollectionTime)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Sample sample, CancellationToken cancellationToken = default)
    {
        await _context.Samples.AddAsync(sample, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Sample sample, CancellationToken cancellationToken = default)
    {
        _context.Samples.Update(sample);
        await _context.SaveChangesAsync(cancellationToken);
    }
}