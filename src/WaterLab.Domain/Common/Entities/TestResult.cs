using WaterLab.Domain.Common;
using WaterLab.Domain.Enums;

using WaterLab.Domain.Common;

namespace WaterLab.Domain.Entities;

public class TestResult : BaseEntity
{
    public int SampleId { get; set; }

    public int ParameterId { get; set; }

    public decimal MeasuredValue { get; set; }

    public bool IsCompliant { get; set; }

    public Sample? Sample { get; set; }

    public TestParameter? Parameter { get; set; }
}