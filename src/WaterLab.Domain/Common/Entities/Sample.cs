using WaterLab.Domain.Common;
using WaterLab.Domain.Enums;

namespace WaterLab.Domain.Entities;

public class Sample : BaseEntity
{
    public string SampleCode { get; set; } = string.Empty;

    public DateTime CollectionTime { get; set; }

    public bool ConditionVerified { get; set; }

    public SampleStatus Status { get; set; } = SampleStatus.Received;

    public int SourceId { get; set; }

    public int ReceivedById { get; set; }

    public int? AssignedAnalystId { get; set; }

    public int? CollectedById { get; set; }

    public int? ApprovedById { get; set; }

    public SampleSource? Source { get; set; }

    public Receptionist? ReceivedBy { get; set; }

    public LabAnalyst? AssignedAnalyst { get; set; }

    public FieldEngineer? CollectedBy { get; set; }

    public LabManager? ApprovedBy { get; set; }

    public ICollection<TestResult> TestResults { get; set; } = new List<TestResult>();

    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();

    public string GetProgress()
    {
        if (TestResults.Count == 0)
            return "0/0";

        int completed = TestResults.Count(r => r.MeasuredValue != 0 || r.IsCompliant);
        return $"{completed}/{TestResults.Count}";
    }

    public bool IsComplete() =>
        TestResults.Count > 0 && TestResults.All(r => r.IsCompliant || Status == SampleStatus.NonCompliant);
}