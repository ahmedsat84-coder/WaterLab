using WaterLab.Domain.Entities;

namespace WaterLab.application.Interfaces;

public interface ISampleRepository
{
    Task<Sample?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Sample>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Sample>> SearchAsync(string? query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Sample>> GetByAnalystIdAsync(int analystId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Sample>> GetByCollectorIdAsync(int collectorId, CancellationToken cancellationToken = default);
    Task AddAsync(Sample sample, CancellationToken cancellationToken = default);
    Task UpdateAsync(Sample sample, CancellationToken cancellationToken = default);
    Task<bool> SampleCodeExistsAsync(string sampleCode, CancellationToken cancellationToken = default);
}