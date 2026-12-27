using WaterLab.Domain.Common;

namespace WaterLab.Domain.Entities;

public class Alert : BaseEntity
{
    public int SampleId { get; set; }

    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Sample? Sample { get; set; }
}