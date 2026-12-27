namespace WaterLab.application.DTOs;

public record CreateSampleDto(
    int SourceId,
    int ReceivedById,
    int? CollectedById,
    DateTime CollectionTime,
    bool ConditionVerified
);

public record SampleSummaryDto(
    int Id,
    string SampleCode,
    string SourceName,
    string Status,
    string Progress,
    bool ConditionVerified
);

public record RecordTestResultDto(
    int SampleId,
    int ParameterId,
    decimal MeasuredValue
);

public record AlertDto(
    int Id,
    int SampleId,
    string Message,
    DateTime CreatedAt
);