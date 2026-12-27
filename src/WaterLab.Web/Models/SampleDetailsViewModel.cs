namespace WaterLab.Web.Models;

public class SampleDetailsViewModel
{
    public int SampleId { get; set; }
    public string Location { get; set; } = string.Empty;
    public string CollectionDate { get; set; } = string.Empty;
    public string AnalystName { get; set; } = "—";
    public string Status { get; set; } = "Pending";
    public List<ParameterResultRow> Parameters { get; set; } = new();
}

public class ParameterResultRow
{
    public string ParameterName { get; set; } = string.Empty;
    public string MeasuredValue { get; set; } = "Not recorded";
    public string AcceptableRange { get; set; } = "—";
    public string Result { get; set; } = "Missing";
}

