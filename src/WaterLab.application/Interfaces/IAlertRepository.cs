using WaterLab.Domain.Entities;

namespace WaterLab.application.Interfaces;

public interface IAlertRepository
{
    Task AddAsync(Alert alert, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Alert>> GetBySampleIdAsync(int sampleId, CancellationToken cancellationToken = default);
}