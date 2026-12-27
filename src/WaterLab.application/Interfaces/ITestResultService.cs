using WaterLab.application.DTOs;

namespace WaterLab.application.Interfaces;

public interface ITestResultService
{
    Task<AlertDto?> RecordResultAsync(RecordTestResultDto dto, CancellationToken cancellationToken = default);
}