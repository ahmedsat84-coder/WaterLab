using WaterLab.Domain.Common;

namespace WaterLab.Domain.Entities;

public class TestParameter : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public decimal MinLimit { get; set; }

    public decimal MaxLimit { get; set; }

    public bool IsMandatory { get; set; }

    public ICollection<TestResult> TestResults { get; set; } = new List<TestResult>();

    public bool IsWithinLimits(decimal value) => value >= MinLimit && value <= MaxLimit;
}