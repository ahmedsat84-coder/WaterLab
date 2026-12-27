using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;
using WaterLab.Web.Models;

namespace WaterLab.Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? sampleId, CancellationToken cancellationToken = default)
    {
        var samples = await _db.Samples
            .AsNoTracking()
            .Include(s => s.Source)
            .Include(s => s.AssignedAnalyst)
            .Include(s => s.TestResults)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var selected = samples.FirstOrDefault(s => s.Id == sampleId) ?? samples.FirstOrDefault();

        var parameters = await _db.TestParameters
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var resultsByParam = selected is null
            ? new Dictionary<int, TestResult>()
            : selected.TestResults.ToDictionary(r => r.ParameterId, r => r);

        var rows = parameters
            .Where(p => resultsByParam.ContainsKey(p.Id))
            .Select(p =>
            {
                var res = resultsByParam[p.Id];
                var minRounded = Math.Round(p.MinLimit, 2, MidpointRounding.AwayFromZero);
                var maxRounded = Math.Round(p.MaxLimit, 2, MidpointRounding.AwayFromZero);
                var limitsText = $"{minRounded:0.00} - {maxRounded:0.00} {p.Unit}".Trim();
                var valRounded = Math.Round(res.MeasuredValue, 2, MidpointRounding.AwayFromZero);

                return new ReportResultRowVm
                {
                    ParameterName = p.Name,
                    Category = InferCategory(p.Name),
                    LimitsText = limitsText,
                    ObservedValueText = $"{valRounded:0.00} {p.Unit}".Trim(),
                    Verdict = res.IsCompliant ? "PASSED" : "FAILED",
                    IsPassed = res.IsCompliant,
                    IsMissing = false
                };
            })
            .ToList();

        var cleanSourceName = ResolveCleanSourceName(selected?.Source);

        var vm = new ReportsViewModel
        {
            SelectedSampleId = selected?.Id ?? 0,
            SampleCode = selected?.SampleCode ?? "-",
            CertificateId = string.Empty,
            SourceName = cleanSourceName,
            SourceNameAr = string.Empty,
            SourceType = string.Empty,
            Location = string.Empty,
            Status = selected?.Status.ToString() ?? "-",
            AnalystName = selected?.AssignedAnalyst?.FullName ?? (User.Identity?.Name ?? "Unassigned"),
            CollectionTimeUtc = selected?.CollectionTime ?? DateTime.UtcNow,
            CompletedCount = rows.Count,
            TotalParametersCount = parameters.Count,
            Samples = samples.Select(s => new ReportSampleOptionVm
            {
                Id = s.Id,
                Label = $"{s.SampleCode} - {ResolveCleanSourceName(s.Source)}"
            }).ToList(),
            Rows = rows
        };

        return View(vm);
    }

    private static string ResolveCleanSourceName(SampleSource? source)
    {
        if (source is null)
            return "-";

        var ar = source.NameAr?.Trim();
        var en = source.Name?.Trim();

        // Prefer Arabic custom label when English is a placeholder
        if (!string.IsNullOrWhiteSpace(ar) &&
            (string.IsNullOrWhiteSpace(en) || string.Equals(en, "Custom Source", StringComparison.OrdinalIgnoreCase)))
        {
            return ar;
        }

        if (!string.IsNullOrWhiteSpace(en) && !string.Equals(en, "Custom Source", StringComparison.OrdinalIgnoreCase))
            return en;

        return !string.IsNullOrWhiteSpace(ar) ? ar : "-";
    }

    private static string InferCategory(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("coli") || n.Contains("micro") || n.Contains("bacteria"))
            return "Microbiological";
        if (n.Contains("turbidity") || n.Contains("temp") || n.Contains("color") || n.Contains("odor"))
            return "Physical";
        return "Chemical";
    }
}