using WaterLab.application.DTOs;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Common.Exceptions;
using WaterLab.Domain.Entities;
using WaterLab.Domain.Enums;

namespace WaterLab.application.Services;

public class SampleService : ISampleService
{
    private readonly ISampleRepository _sampleRepository;
    private readonly ISampleSourceRepository _sourceRepository;
    private readonly ITestParameterRepository _parameterRepository;

    public SampleService(
        ISampleRepository sampleRepository,
        ISampleSourceRepository sourceRepository,
        ITestParameterRepository parameterRepository)
    {
        _sampleRepository = sampleRepository;
        _sourceRepository = sourceRepository;
        _parameterRepository = parameterRepository;
    }

    public async Task<SampleSummaryDto> RegisterSampleAsync(CreateSampleDto dto, CancellationToken cancellationToken = default)
    {
        var source = await _sourceRepository.GetByIdAsync(dto.SourceId, cancellationToken)
            ?? throw new NotFoundException($"SampleSource with id {dto.SourceId} was not found.");

        string code;
        do
        {
            code = $"WL-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        } while (await _sampleRepository.SampleCodeExistsAsync(code, cancellationToken));

        var collectionTimeUtc = dto.CollectionTime.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(dto.CollectionTime, DateTimeKind.Utc)
            : dto.CollectionTime.ToUniversalTime();

        var sample = new Sample
        {
            SampleCode = code,
            SourceId = dto.SourceId,
            ReceivedById = dto.ReceivedById,
            CollectedById = dto.CollectedById,
            CollectionTime = collectionTimeUtc,
            ConditionVerified = dto.ConditionVerified,
            Status = SampleStatus.Received
        };

        await _sampleRepository.AddAsync(sample, cancellationToken);

        return new SampleSummaryDto(
            sample.Id,
            sample.SampleCode,
            source.Name,
            sample.Status.ToString(),
            sample.GetProgress(),
            sample.ConditionVerified);
    }

    public async Task AssignAnalystAsync(int sampleId, int analystId, CancellationToken cancellationToken = default)
    {
        var sample = await _sampleRepository.GetByIdAsync(sampleId, cancellationToken)
            ?? throw new NotFoundException($"Sample with id {sampleId} was not found.");

        sample.AssignedAnalystId = analystId;
        if (sample.Status == SampleStatus.Received)
            sample.Status = SampleStatus.InTesting;

        await _sampleRepository.UpdateAsync(sample, cancellationToken);
    }

    public async Task<bool> ApproveSampleAsync(int sampleId, int managerId, CancellationToken cancellationToken = default)
    {
        var sample = await _sampleRepository.GetByIdAsync(sampleId, cancellationToken)
            ?? throw new NotFoundException($"Sample with id {sampleId} was not found.");

        var mandatoryParams = await _parameterRepository.GetMandatoryAsync(cancellationToken);
        var recordedIds = sample.TestResults.Select(r => r.ParameterId).ToHashSet();

        if (mandatoryParams.Any(p => !recordedIds.Contains(p.Id)))
            throw new DomainException("Cannot approve sample before all mandatory parameters are recorded.");

        if (sample.TestResults.Any(r => !r.IsCompliant))
            throw new DomainException("Cannot approve sample with non-compliant test results.");

        sample.ApprovedById = managerId;
        sample.Status = SampleStatus.Approved;

        await _sampleRepository.UpdateAsync(sample, cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<SampleSummaryDto>> SearchSamplesAsync(string? query, CancellationToken cancellationToken = default)
    {
        var samples = await _sampleRepository.SearchAsync(query, cancellationToken);
        return samples.Select(s => new SampleSummaryDto(
            s.Id,
            s.SampleCode,
            s.Source?.Name ?? string.Empty,
            s.Status.ToString(),
            s.GetProgress(),
            s.ConditionVerified)).ToList();
    }
}