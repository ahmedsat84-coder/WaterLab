using WaterLab.Domain.Entities;

namespace WaterLab.application.Interfaces;

public interface ISampleSourceRepository
{
    Task<SampleSource?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SampleSource>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(SampleSource source, CancellationToken cancellationToken = default);
    Task UpdateAsync(SampleSource source, CancellationToken cancellationToken = default);
}