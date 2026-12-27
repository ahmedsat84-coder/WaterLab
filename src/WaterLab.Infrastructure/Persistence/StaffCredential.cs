namespace WaterLab.Infrastructure.Persistence;

public class StaffCredential
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}