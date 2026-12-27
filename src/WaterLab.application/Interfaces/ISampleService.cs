using WaterLab.application.DTOs;

namespace WaterLab.application.Interfaces;

public interface ISampleService
{
    Task<SampleSummaryDto> RegisterSampleAsync(CreateSampleDto dto, CancellationToken cancellationToken = default);
    Task AssignAnalystAsync(int sampleId, int analystId, CancellationToken cancellationToken = default);
    Task<bool> ApproveSampleAsync(int sampleId, int managerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SampleSummaryDto>> SearchSamplesAsync(string? query, CancellationToken cancellationToken = default);
}