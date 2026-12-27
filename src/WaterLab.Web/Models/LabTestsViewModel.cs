using System.ComponentModel.DataAnnotations;

namespace WaterLab.Web.Models;

public class LabTestSampleOptionVm
{
    public int Id { get; set; }

    public string Label { get; set; } = string.Empty;
}

public class LabTestItemVm
{
    public int ParameterId { get; set; }

    public string ParameterName { get; set; } = string.Empty;

    public string Group { get; set; } = "Chemical";

    public string Unit { get; set; } = string.Empty;

    public decimal MinLimit { get; set; }

    public decimal MaxLimit { get; set; }

    public bool IsMandatory { get; set; }

    [DisplayFormat(DataFormatString = "{0:0.00}", ApplyFormatInEditMode = true)]
    public decimal? MeasuredValue { get; set; }

    public string Status { get; set; } = "Pending";
}

public class LabTestAuditVm
{
    public string Action { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public string PerformedBy { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}

public class LabTestsViewModel
{
    public int SelectedSampleId { get; set; }

    public string SampleCode { get; set; } = "-";

    public string SourceDisplay { get; set; } = "-";

    public string AnalystName { get; set; } = "-";

    public string ActiveGroup { get; set; } = "All";

    public string? StatusMessage { get; set; }

    public string? ErrorMessage { get; set; }

    public List<LabTestSampleOptionVm> Samples { get; set; } = new();

    public List<LabTestItemVm> Rows { get; set; } = new();

    public List<LabTestAuditVm> AuditEntries { get; set; } = new();
}