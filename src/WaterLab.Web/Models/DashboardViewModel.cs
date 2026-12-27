namespace WaterLab.Web.Models;

public class DashboardSampleRowVm
{
    public int SampleId { get; set; }

    public string Code { get; set; } = "-";

    public string Location { get; set; } = "-";

    public string ProgressText { get; set; } = "0/0";

    public string Temperature { get; set; } = "—";

    public string Ph { get; set; } = "—";

    public string Tds { get; set; } = "—";

    public string Conductivity { get; set; } = "—";

    public string Clo2 { get; set; } = "—";

    public string Turbidity { get; set; } = "—";

    public string Status { get; set; } = "-";
}

public class DashboardViewModel
{
    public int TotalSamplesToday { get; set; }

    public int PendingTests { get; set; }

    public int CompliantCount { get; set; }

    public int OutOfSpecCount { get; set; }

    public List<DashboardSampleRowVm> RecentSamples { get; set; } = new();
}