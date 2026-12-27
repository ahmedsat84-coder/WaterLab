namespace WaterLab.Domain.Entities;

public class LabAnalyst : Person
{
    public ICollection<Sample> AssignedSamples { get; set; } = new List<Sample>();

    public IReadOnlyList<Sample> GetAssignedSamples() => AssignedSamples.ToList();
}