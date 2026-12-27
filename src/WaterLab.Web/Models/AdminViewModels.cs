namespace WaterLab.Web.Models;

public class StaffAccountRow
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
}

public class TestParameterRow
{
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "-";
    public string Minimum { get; set; } = "0";
    public string Maximum { get; set; } = "0";
    public string Mandatory { get; set; } = "Yes";
}

public class SampleSourceRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
}