using System.ComponentModel.DataAnnotations;

namespace WaterLab.Web.Models;

public class SourceOptionItemVm
{
    public int Id { get; set; }

    public string DisplayLabel { get; set; } = string.Empty;
}

public class StaffOptionItemVm
{
    public int Id { get; set; }

    public string DisplayLabel { get; set; } = string.Empty;
}

public class ParameterSelectionItemVm
{
    public int ParameterId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = "Chemical";

    public string Unit { get; set; } = string.Empty;

    public bool IsMandatory { get; set; }

    public bool Selected { get; set; }
}

public class SampleCreateViewModel
{
    [Display(Name = "Sample Source")]
    public string? CustomSourceName { get; set; }

    public int? SourceId { get; set; }

    // Optional user from inside the lab
    [Display(Name = "Received By")]
    public int? ReceivedById { get; set; }

    // Optional user from inside the lab (when using the combined selector)
    [Display(Name = "Collected By")]
    public int? CollectedById { get; set; }

    // Combined selector value: "user:{id}", "external", or empty
    public string? CollectedBySelection { get; set; }

    // Free-text collector name when collected from outside the lab
    [Display(Name = "External Collector")]
    public string? ExternalCollectorName { get; set; }

    [Required]
    [Display(Name = "Collection Time (UTC)")]
    public DateTime CollectionTime { get; set; } = DateTime.UtcNow;

    public List<SourceOptionItemVm> Sources { get; set; } = new();

    public List<StaffOptionItemVm> LabUsers { get; set; } = new();

    public List<ParameterSelectionItemVm> Parameters { get; set; } = new();
}