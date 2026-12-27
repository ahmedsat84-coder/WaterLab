using WaterLab.Domain.Common;

namespace WaterLab.Domain.Entities;

public abstract class Person : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
}