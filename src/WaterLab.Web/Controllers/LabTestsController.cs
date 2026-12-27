using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;
using WaterLab.Domain.Enums;
using WaterLab.Infrastructure.Persistence;
using WaterLab.Web.Models;

namespace WaterLab.Web.Controllers;

[Authorize]
public class LabTestsController : Controller
{
    private readonly AppDbContext _db;

    public LabTestsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? sampleId, string? group, CancellationToken cancellationToken = default)
    {
        var samples = await _db.Samples
            .AsNoTracking()
            .Include(s => s.Source)
            .Include(s => s.AssignedAnalyst)
            .OrderByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        var selected = samples.FirstOrDefault(s => s.Id == sampleId) ?? samples.FirstOrDefault();

        var parameters = await _db.TestParameters
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var existingResults = selected is null
            ? new Dictionary<int, TestResult>()
            : await _db.TestResults
                .AsNoTracking()
                .Where(r => r.SampleId == selected.Id)
                .ToDictionaryAsync(r => r.ParameterId, cancellationToken);

        var rows = parameters.Select(p =>
        {
            existingResults.TryGetValue(p.Id, out var res);
            var category = InferCategory(p.Name);
            decimal? measured = res is null ? null : Math.Round(res.MeasuredValue, 2, MidpointRounding.AwayFromZero);

            return new LabTestItemVm
            {
                ParameterId = p.Id,
                ParameterName = p.Name,
                Group = category,
                Unit = p.Unit,
                MinLimit = Math.Round(p.MinLimit, 2, MidpointRounding.AwayFromZero),
                MaxLimit = Math.Round(p.MaxLimit, 2, MidpointRounding.AwayFromZero),
                IsMandatory = p.IsMandatory,
                MeasuredValue = measured,
                Status = res is null
                    ? "Pending"
                    : (res.IsCompliant ? "Compliant" : "Non-Compliant")
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(group) && !string.Equals(group, "All", StringComparison.OrdinalIgnoreCase))
        {
            rows = rows.Where(r => string.Equals(r.Group, group, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var audits = selected is null
            ? new List<AuditLog>()
            : await _db.AuditLogs
                .AsNoTracking()
                .Where(a => a.EntityId == selected.Id.ToString() && (a.EntityName == "Sample" || a.EntityName == "TestResult"))
                .OrderByDescending(a => a.CreatedAtUtc)
                .Take(10)
                .ToListAsync(cancellationToken);

        var selectedSourceName = CleanSourceName(selected?.Source);

        var vm = new LabTestsViewModel
        {
            SelectedSampleId = selected?.Id ?? 0,
            SampleCode = selected?.SampleCode ?? "-",
            SourceDisplay = selectedSourceName,
            AnalystName = selected?.AssignedAnalyst?.FullName ?? (User.Identity?.Name ?? "Unassigned"),
            ActiveGroup = string.IsNullOrWhiteSpace(group) ? "All" : group,
            StatusMessage = TempData["Success"] as string,
            ErrorMessage = TempData["Error"] as string,
            Samples = samples.Select(s => new LabTestSampleOptionVm
            {
                Id = s.Id,
                Label = $"{s.SampleCode} - {CleanSourceName(s.Source)}"
            }).ToList(),
            Rows = rows,
            AuditEntries = audits.Select(a => new LabTestAuditVm
            {
                Action = a.Action,
                Details = NormalizeAuditSource(a.Details ?? string.Empty),
                PerformedBy = a.PerformedBy,
                CreatedAtUtc = a.CreatedAtUtc
            }).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSequence(LabTestsViewModel model, CancellationToken cancellationToken = default)
    {
        if (model.SelectedSampleId <= 0)
        {
            TempData["Error"] = "Please select a valid sample.";
            return RedirectToAction(nameof(Index));
        }

        var sample = await _db.Samples
            .Include(s => s.TestResults)
            .FirstOrDefaultAsync(s => s.Id == model.SelectedSampleId, cancellationToken);

        if (sample is null)
        {
            TempData["Error"] = "Sample not found.";
            return RedirectToAction(nameof(Index));
        }

        var parameters = await _db.TestParameters
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var existingByParam = sample.TestResults.ToDictionary(r => r.ParameterId, r => r);
        var changes = 0;

        foreach (var row in model.Rows)
        {
            if (!row.MeasuredValue.HasValue)
                continue;

            if (!parameters.TryGetValue(row.ParameterId, out var param))
                continue;

            var roundedValue = Math.Round(row.MeasuredValue.Value, 2, MidpointRounding.AwayFromZero);
            var isCompliant = roundedValue >= param.MinLimit && roundedValue <= param.MaxLimit;

            if (existingByParam.TryGetValue(row.ParameterId, out var existing))
            {
                if (existing.MeasuredValue != roundedValue || existing.IsCompliant != isCompliant)
                {
                    existing.MeasuredValue = roundedValue;
                    existing.IsCompliant = isCompliant;
                    changes++;
                }
            }
            else
            {
                var entity = new TestResult
                {
                    SampleId = sample.Id,
                    ParameterId = row.ParameterId,
                    MeasuredValue = roundedValue,
                    IsCompliant = isCompliant
                };
                await _db.TestResults.AddAsync(entity, cancellationToken);
                changes++;
            }
        }

        var anyNonCompliant = await _db.TestResults
            .Where(r => r.SampleId == sample.Id)
            .AnyAsync(r => !r.IsCompliant, cancellationToken);

        sample.Status = anyNonCompliant ? SampleStatus.NonCompliant : SampleStatus.InTesting;

        if (changes > 0)
        {
            _db.AuditLogs.Add(new AuditLog
            {
                EntityName = "TestResult",
                EntityId = sample.Id.ToString(),
                Action = "Upsert",
                Details = $"Saved/updated {changes} parameter result(s) rounded to 2 decimals for {sample.SampleCode}.",
                PerformedBy = User.Identity?.Name ?? "LabAnalyst",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        TempData["Success"] = changes > 0
            ? $"Saved {changes} result(s) for {sample.SampleCode}."
            : "No new changes to save.";

        return RedirectToAction(nameof(Index), new { sampleId = sample.Id, group = model.ActiveGroup });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveResult(
        int sampleId,
        int parameterId,
        string? group,
        CancellationToken cancellationToken = default)
    {
        var sample = await _db.Samples.FirstOrDefaultAsync(s => s.Id == sampleId, cancellationToken);
        if (sample is null)
        {
            TempData["Error"] = "Sample not found.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _db.TestResults
            .Include(r => r.Parameter)
            .FirstOrDefaultAsync(r => r.SampleId == sampleId && r.ParameterId == parameterId, cancellationToken);

        if (result is null)
        {
            TempData["Error"] = "No saved test result found to remove for this parameter.";
            return RedirectToAction(nameof(Index), new { sampleId, group });
        }

        var paramName = result.Parameter?.Name ?? $"Parameter #{parameterId}";
        _db.TestResults.Remove(result);
        await _db.SaveChangesAsync(cancellationToken);

        var remainingResults = await _db.TestResults
            .Where(r => r.SampleId == sampleId)
            .ToListAsync(cancellationToken);

        sample.Status = remainingResults.Count == 0
            ? SampleStatus.Received
            : (remainingResults.Any(r => !r.IsCompliant) ? SampleStatus.NonCompliant : SampleStatus.InTesting);

        _db.AuditLogs.Add(new AuditLog
        {
            EntityName = "TestResult",
            EntityId = sample.Id.ToString(),
            Action = "Delete",
            Details = $"Removed test result '{paramName}' from {sample.SampleCode}.",
            PerformedBy = User.Identity?.Name ?? "LabAnalyst",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        TempData["Success"] = $"Removed '{paramName}' result from {sample.SampleCode}.";
        return RedirectToAction(nameof(Index), new { sampleId, group });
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

    private static string NormalizeAuditSource(string details)
    {
        return details
            .Replace("Custom Source / Custom Source / ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Custom Source / ", string.Empty, StringComparison.OrdinalIgnoreCase);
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