namespace WaterLab.Domain.Entities;

public class Receptionist : Person
{
    public ICollection<Sample> ReceivedSamples { get; set; } = new List<Sample>();
}
