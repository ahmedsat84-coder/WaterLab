using Microsoft.EntityFrameworkCore;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;

namespace WaterLab.Infrastructure.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly AppDbContext _context;

    public AlertRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Alert>> GetBySampleIdAsync(int sampleId, CancellationToken cancellationToken = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(a => a.SampleId == sampleId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Alert alert, CancellationToken cancellationToken = default)
    {
        await _context.Alerts.AddAsync(alert, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}