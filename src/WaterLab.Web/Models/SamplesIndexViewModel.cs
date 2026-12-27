using WaterLab.application.DTOs;

namespace WaterLab.Web.Models;

public class SampleSummaryVm
{
    public string Location { get; set; } = "-";
    public string ProgressText { get; set; } = "0/0";
    public string Temperature { get; set; } = "—";
    public string Ph { get; set; } = "—";
    public string Tds { get; set; } = "—";
    public string Conductivity { get; set; } = "—";
    public string Clo2 { get; set; } = "—";
    public string Turbidity { get; set; } = "—";
}

public class SamplesIndexViewModel
{
    public IReadOnlyList<SampleSummaryDto> Samples { get; set; } = Array.Empty<SampleSummaryDto>();
    public string? Query { get; set; }
    public string? StatusMessage { get; set; }
    public string? ErrorMessage { get; set; }
}