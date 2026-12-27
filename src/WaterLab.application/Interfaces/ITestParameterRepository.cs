using WaterLab.Domain.Entities;

namespace WaterLab.application.Interfaces;

public interface ITestParameterRepository
{
    Task<TestParameter?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TestParameter>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TestParameter>> GetMandatoryAsync(CancellationToken cancellationToken = default);
    Task AddAsync(TestParameter parameter, CancellationToken cancellationToken = default);
    Task UpdateAsync(TestParameter parameter, CancellationToken cancellationToken = default);
    Task DeleteAsync(TestParameter parameter, CancellationToken cancellationToken = default);
}