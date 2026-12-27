using WaterLab.Domain.Common;

namespace WaterLab.Domain.Entities;

public class SampleSource : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? NameAr { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public ICollection<Sample> Samples { get; set; } = new List<Sample>();

    public string DisplayName(bool preferArabic = false)
    {
        if (preferArabic && !string.IsNullOrWhiteSpace(NameAr))
        {
            return string.IsNullOrWhiteSpace(Name) ? NameAr : $"{NameAr} ({Name})";
        }

        return !string.IsNullOrWhiteSpace(NameAr) ? $"{Name} / {NameAr}" : Name;
    }
}