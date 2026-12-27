using WaterLab.Domain.Enums;

namespace WaterLab.Domain.Entities;

public class LabManager : Person
{
    public ICollection<Sample> ApprovedSamples { get; set; } = new List<Sample>();

    public bool ApproveSample(Sample sample)
    {
        if (!sample.IsComplete())
            return false;

        sample.Status = SampleStatus.Approved;
        sample.ApprovedById = Id;
        return true;
    }
}