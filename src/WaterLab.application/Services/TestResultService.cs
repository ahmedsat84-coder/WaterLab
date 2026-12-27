using WaterLab.application.DTOs;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Common.Exceptions;
using WaterLab.Domain.Entities;
using WaterLab.Domain.Enums;
using WaterLab.Domain.Common.Exceptions;

namespace WaterLab.application.Services;

public class TestResultService : ITestResultService
{
    private readonly ISampleRepository _sampleRepository;
    private readonly ITestParameterRepository _parameterRepository;
    private readonly IAlertRepository _alertRepository;

    public TestResultService(
        ISampleRepository sampleRepository,
        ITestParameterRepository parameterRepository,
        IAlertRepository alertRepository)
    {
        _sampleRepository = sampleRepository;
        _parameterRepository = parameterRepository;
        _alertRepository = alertRepository;
    }

    public async Task<AlertDto?> RecordResultAsync(RecordTestResultDto dto, CancellationToken cancellationToken = default)
    {
        var sample = await _sampleRepository.GetByIdAsync(dto.SampleId, cancellationToken)
            ?? throw new NotFoundException($"Sample with id {dto.SampleId} was not found.");

        var parameter = await _parameterRepository.GetByIdAsync(dto.ParameterId, cancellationToken)
            ?? throw new NotFoundException($"TestParameter with id {dto.ParameterId} was not found.");

        bool isCompliant = parameter.IsWithinLimits(dto.MeasuredValue);

        var result = new TestResult
        {
            SampleId = sample.Id,
            ParameterId = parameter.Id,
            MeasuredValue = dto.MeasuredValue,
            IsCompliant = isCompliant
        };

        sample.TestResults.Add(result);
        if (!isCompliant)
            sample.Status = SampleStatus.NonCompliant;
        else if (sample.Status != SampleStatus.NonCompliant)
            sample.Status = SampleStatus.InTesting;

        await _sampleRepository.UpdateAsync(sample, cancellationToken);

        if (isCompliant)
            return null;

        var alert = new Alert
        {
            SampleId = sample.Id,
            Message = $"Non-compliant {parameter.Name}: {dto.MeasuredValue} {parameter.Unit} (allowed {parameter.MinLimit}-{parameter.MaxLimit}).",
            CreatedAt = DateTime.UtcNow
        };

        await _alertRepository.AddAsync(alert, cancellationToken);

        return new AlertDto(alert.Id, alert.SampleId, alert.Message, alert.CreatedAt);
    }
}