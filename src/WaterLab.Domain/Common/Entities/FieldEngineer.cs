namespace WaterLab.Domain.Entities;

public class FieldEngineer : Person
{
    public ICollection<Sample> CollectedSamples { get; set; } = new List<Sample>();

    public IReadOnlyList<Sample> GetMySamples() => CollectedSamples.ToList();
}