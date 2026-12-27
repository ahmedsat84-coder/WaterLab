using Microsoft.EntityFrameworkCore;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;

namespace WaterLab.Infrastructure.Repositories;

public class TestParameterRepository : ITestParameterRepository
{
    private readonly AppDbContext _context;

    public TestParameterRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TestParameter?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.TestParameters
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<TestParameter>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.TestParameters
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TestParameter>> GetMandatoryAsync(CancellationToken cancellationToken = default)
    {
        return await _context.TestParameters
            .AsNoTracking()
            .Where(p => p.IsMandatory)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TestParameter parameter, CancellationToken cancellationToken = default)
    {
        await _context.TestParameters.AddAsync(parameter, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TestParameter parameter, CancellationToken cancellationToken = default)
    {
        _context.TestParameters.Update(parameter);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(TestParameter parameter, CancellationToken cancellationToken = default)
    {
        _context.TestParameters.Remove(parameter);
        await _context.SaveChangesAsync(cancellationToken);
    }
}