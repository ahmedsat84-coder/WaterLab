using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;
using WaterLab.Domain.Enums;
using WaterLab.Infrastructure.Persistence;
using WaterLab.Web.Models;

namespace WaterLab.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var todayUtc = DateTime.UtcNow.Date;

        var totalParametersCount = await _db.TestParameters
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var recentSamples = await _db.Samples
            .AsNoTracking()
            .Include(s => s.Source)
            .Include(s => s.TestResults)
                .ThenInclude(r => r.Parameter)
            .OrderByDescending(s => s.Id)
            .Take(10)
            .ToListAsync(cancellationToken);

        var allResults = await _db.TestResults
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var samplesToday = await _db.Samples
            .AsNoTracking()
            .CountAsync(s => s.CollectionTime >= todayUtc, cancellationToken);

        var pendingTests = await _db.Samples
            .AsNoTracking()
            .CountAsync(s => s.Status == SampleStatus.Received || s.Status == SampleStatus.InTesting, cancellationToken);

        var compliantCount = allResults.Count(r => r.IsCompliant);
        var outOfSpecCount = allResults.Count(r => !r.IsCompliant);

        var rows = recentSamples.Select(s =>
        {
            var valuesByKey = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

            foreach (var r in s.TestResults)
            {
                var rounded = Math.Round(r.MeasuredValue, 2, MidpointRounding.AwayFromZero);
                var key = NormalizeParameterKey(r.Parameter?.Name ?? string.Empty);
                if (!string.IsNullOrWhiteSpace(key))
                {
                    valuesByKey[key] = rounded;
                }
            }

            var completed = s.TestResults.Select(r => r.ParameterId).Distinct().Count();
            var total = totalParametersCount > 0 ? totalParametersCount : completed;

            return new DashboardSampleRowVm
            {
                SampleId = s.Id,
                Code = s.SampleCode,
                Location = CleanSourceName(s.Source),
                ProgressText = $"{completed}/{total}",
                Temperature = FormatMetric(valuesByKey, "temp"),
                Ph = FormatMetric(valuesByKey, "ph"),
                Tds = FormatMetric(valuesByKey, "tds"),
                Conductivity = FormatMetric(valuesByKey, "cond"),
                Clo2 = FormatMetric(valuesByKey, "clo2", "chlorine"),
                Turbidity = FormatMetric(valuesByKey, "turb"),
                Status = s.Status.ToString()
            };
        }).ToList();

        var vm = new DashboardViewModel
        {
            TotalSamplesToday = samplesToday > 0 ? samplesToday : recentSamples.Count,
            PendingTests = pendingTests,
            CompliantCount = compliantCount,
            OutOfSpecCount = outOfSpecCount,
            RecentSamples = rows
        };

        return View(vm);
    }

    private static string FormatMetric(Dictionary<string, decimal> map, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (map.TryGetValue(k, out var val))
                return val.ToString("0.00");
        }
        return "—";
    }

    private static string NormalizeParameterKey(string name)
    {
        var n = name.Trim().ToLowerInvariant();
        if (n.Contains("temp")) return "temp";
        if (n == "ph" || n.Contains("ph")) return "ph";
        if (n.Contains("tds")) return "tds";
        if (n.Contains("cond")) return "cond";
        if (n.Contains("clo2") || n.Contains("dioxide")) return "clo2";
        if (n.Contains("chlorine")) return "chlorine";
        if (n.Contains("turb")) return "turb";
        return n;
    }

    private static string CleanSourceName(SampleSource? source)
    {
        if (source is null)
            return "-";

        var ar = source.NameAr?.Trim();
        var en = source.Name?.Trim();

        if (!string.IsNullOrWhiteSpace(ar) &&
            (string.IsNullOrWhiteSpace(en) || string.Equals(en, "Custom Source", StringComparison.OrdinalIgnoreCase)))
        {
            return ar;
        }

        if (!string.IsNullOrWhiteSpace(en) && !string.Equals(en, "Custom Source", StringComparison.OrdinalIgnoreCase))
            return en;

        return !string.IsNullOrWhiteSpace(ar) ? ar : "-";
    }
}