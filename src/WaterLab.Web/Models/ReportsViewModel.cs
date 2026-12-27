namespace WaterLab.Web.Models;

public class ReportSampleOptionVm
{
    public int Id { get; set; }

    public string Label { get; set; } = string.Empty;
}

public class ReportResultRowVm
{
    public string ParameterName { get; set; } = string.Empty;

    public string Category { get; set; } = "Chemical";

    public string LimitsText { get; set; } = string.Empty;

    public string ObservedValueText { get; set; } = "Pending";

    public string Verdict { get; set; } = "Pending Analysis";

    public bool IsPassed { get; set; }

    public bool IsMissing { get; set; }
}

public class ReportsViewModel
{
    public int SelectedSampleId { get; set; }

    public string SampleCode { get; set; } = "-";

    public string CertificateId { get; set; } = "-";

    public string SourceName { get; set; } = "-";

    public string SourceNameAr { get; set; } = string.Empty;

    public string SourceType { get; set; } = "-";

    public string Location { get; set; } = "-";

    public string Status { get; set; } = "-";

    public string AnalystName { get; set; } = "-";

    public DateTime CollectionTimeUtc { get; set; }

    public int CompletedCount { get; set; }

    public int TotalParametersCount { get; set; }

    public List<ReportSampleOptionVm> Samples { get; set; } = new();

    public List<ReportResultRowVm> Rows { get; set; } = new();
}