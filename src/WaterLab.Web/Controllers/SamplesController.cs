using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.application.DTOs;
using WaterLab.application.Interfaces;
using WaterLab.Domain.Common.Exceptions;
using WaterLab.Domain.Entities;
using WaterLab.Domain.Enums;
using WaterLab.Infrastructure.Persistence;
using WaterLab.Web.Models;

namespace WaterLab.Web.Controllers;

[Authorize]
public class SamplesController : Controller
{
    private readonly ISampleService _sampleService;
    private readonly ITestResultService _testResultService;
    private readonly AppDbContext _db;

    public SamplesController(
        ISampleService sampleService,
        ITestResultService testResultService,
        AppDbContext db)
    {
        _sampleService = sampleService;
        _testResultService = testResultService;
        _db = db;
    }

    // GET: /Samples?query=WL-
    public async Task<IActionResult> Index(string? query, CancellationToken cancellationToken = default)
    {
        var samples = await _sampleService.SearchSamplesAsync(query, cancellationToken);

        var totalParametersCount = await _db.TestParameters
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var dbSamples = await _db.Samples
            .AsNoTracking()
            .Include(s => s.Source)
            .Include(s => s.TestResults)
                .ThenInclude(r => r.Parameter)
            .ToListAsync(cancellationToken);

        var summaries = new Dictionary<int, SampleSummaryVm>();

        foreach (var s in dbSamples)
        {
            var map = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in s.TestResults)
            {
                var rounded = Math.Round(r.MeasuredValue, 2, MidpointRounding.AwayFromZero);
                var key = NormalizeParameterKey(r.Parameter?.Name ?? string.Empty);
                if (!string.IsNullOrWhiteSpace(key))
                    map[key] = rounded;
            }

            var completed = s.TestResults.Select(r => r.ParameterId).Distinct().Count();
            var total = totalParametersCount > 0 ? totalParametersCount : completed;

            summaries[s.Id] = new SampleSummaryVm
            {
                Location = CleanSourceName(s.Source),
                ProgressText = $"{completed}/{total}",
                Temperature = FormatMetric(map, "temp"),
                Ph = FormatMetric(map, "ph"),
                Tds = FormatMetric(map, "tds"),
                Conductivity = FormatMetric(map, "cond"),
                Clo2 = FormatMetric(map, "clo2", "chlorine"),
                Turbidity = FormatMetric(map, "turb")
            };
        }

        ViewBag.SampleSummaries = summaries;

        var vm = new SamplesIndexViewModel
        {
            Samples = samples,
            Query = query,
            StatusMessage = TempData["StatusMessage"] as string ?? TempData["Success"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string ?? TempData["Error"] as string
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var sample = await _db.Samples
            .AsNoTracking()
            .Include(s => s.Source)
            .Include(s => s.AssignedAnalyst)
            .Include(s => s.TestResults)
                .ThenInclude(r => r.Parameter)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (sample is null)
            return NotFound();

        var parameters = await _db.TestParameters
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var resultMap = sample.TestResults.ToDictionary(r => r.ParameterId, r => r);

        var rows = parameters.Select(p =>
        {
            resultMap.TryGetValue(p.Id, out var res);
            return new ParameterResultRow
            {
                ParameterName = p.Name,
                AcceptableRange = $"{p.MinLimit:0.00} - {p.MaxLimit:0.00} {p.Unit}".Trim(),
                Result = res is null ? "Missing" : $"{res.MeasuredValue:0.00} {p.Unit}".Trim()
            };
        }).ToList();

        var vm = new SampleDetailsViewModel
        {
            SampleId = sample.Id,
            Location = CleanSourceName(sample.Source),
            CollectionDate = sample.CollectionTime.ToString("dd MMM yyyy"),
            AnalystName = sample.AssignedAnalyst?.FullName ?? (User.Identity?.Name ?? "Unassigned"),
            Status = sample.Status.ToString(),
            Parameters = rows
        };

        return View(vm);
    }

    // GET: /Samples/Create
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        var vm = await BuildCreateViewModelAsync(new SampleCreateViewModel(), cancellationToken);
        return View(vm);
    }

    // POST: /Samples/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SampleCreateViewModel model, CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var source = await ResolveRequiredSourceAsync(model, cancellationToken);
            if (source is null)
            {
                ModelState.AddModelError(nameof(model.CustomSourceName), "Sample Source is required.");
                var invalidVm = await BuildCreateViewModelAsync(model, cancellationToken);
                return View(invalidVm);
            }

            if (!model.ReceivedById.HasValue || model.ReceivedById.Value <= 0)
            {
                ModelState.AddModelError(nameof(model.ReceivedById), "Received By is required.");
                var invalidVm = await BuildCreateViewModelAsync(model, cancellationToken);
                return View(invalidVm);
            }

            var receiverExists = await _db.People
                .AsNoTracking()
                .AnyAsync(p => p.Id == model.ReceivedById.Value, cancellationToken);

            if (!receiverExists)
            {
                ModelState.AddModelError(nameof(model.ReceivedById), "Selected Received By user does not exist.");
                var invalidVm = await BuildCreateViewModelAsync(model, cancellationToken);
                return View(invalidVm);
            }

            int? collectedById = null;
            string collectorSummary = "Unspecified";

            if (!string.IsNullOrWhiteSpace(model.CollectedBySelection) &&
                model.CollectedBySelection.StartsWith("user:", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(model.CollectedBySelection["user:".Length..], out var parsedUserId))
            {
                collectedById = parsedUserId;
                var userName = await _db.People.AsNoTracking()
                    .Where(p => p.Id == parsedUserId)
                    .Select(p => p.FullName)
                    .FirstOrDefaultAsync(cancellationToken);
                collectorSummary = $"Lab User: {userName ?? $"#{parsedUserId}"}";
            }
            else if (string.Equals(model.CollectedBySelection, "external", StringComparison.OrdinalIgnoreCase) ||
                     !string.IsNullOrWhiteSpace(model.ExternalCollectorName))
            {
                var externalName = string.IsNullOrWhiteSpace(model.ExternalCollectorName)
                    ? "External Collector"
                    : model.ExternalCollectorName.Trim();
                collectorSummary = $"External: {externalName}";
            }
            else if (model.CollectedById.HasValue)
            {
                collectedById = model.CollectedById.Value;
                collectorSummary = $"Lab User #{collectedById.Value}";
            }

            var utcCollectionTime = NormalizeToUtc(model.CollectionTime);
            var nextSeq = (await _db.Samples.MaxAsync(s => (int?)s.Id, cancellationToken) ?? 0) + 1;
            var sampleCode = $"WL-{DateTime.UtcNow:yyyyMMdd}-{nextSeq:000}-{Random.Shared.Next(10, 99)}";

            var sample = new Sample
            {
                SampleCode = sampleCode,
                SourceId = source.Id,
                ReceivedById = model.ReceivedById.Value,
                CollectedById = collectedById,
                AssignedAnalystId = null,
                CollectionTime = utcCollectionTime,
                ConditionVerified = false,
                Status = SampleStatus.Received
            };

            await _db.Samples.AddAsync(sample, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            var selectedParamIds = model.Parameters
                .Where(p => p.Selected)
                .Select(p => p.ParameterId)
                .Distinct()
                .ToList();

            var sourceLabel = CleanSourceName(source);

            _db.AuditLogs.Add(new AuditLog
            {
                EntityName = "Sample",
                EntityId = sample.Id.ToString(),
                Action = "Create",
                Details = $"Registered {sample.SampleCode} | Source: {sourceLabel} | Collector: {collectorSummary} | Parameters: {selectedParamIds.Count}.",
                PerformedBy = User.Identity?.Name ?? "Receptionist",
                CreatedAtUtc = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            TempData["Success"] = $"Registered sample {sample.SampleCode} (#{sample.Id}).";
            return RedirectToAction("Index", "LabTests", new { sampleId = sample.Id });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            var rootMessage = ex.InnerException?.Message ?? ex.Message;
            ModelState.AddModelError(string.Empty, $"Failed to register sample: {rootMessage}");
            var retryVm = await BuildCreateViewModelAsync(model, cancellationToken);
            return View(retryVm);
        }
    }

    // POST: /Samples/AssignAnalyst
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignAnalyst(int sampleId, int analystId, CancellationToken cancellationToken)
    {
        try
        {
            await _sampleService.AssignAnalystAsync(sampleId, analystId, cancellationToken);
            TempData["Success"] = $"Analyst #{analystId} assigned to sample #{sampleId}.";
        }
        catch (NotFoundException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /Samples/Approve
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "LabManager")]
    public async Task<IActionResult> Approve(int sampleId, int managerId, CancellationToken cancellationToken)
    {
        try
        {
            await _sampleService.ApproveSampleAsync(sampleId, managerId, cancellationToken);

            _db.AuditLogs.Add(new AuditLog
            {
                EntityName = "Sample",
                EntityId = sampleId.ToString(),
                Action = "Approve",
                Details = $"Approved sample #{sampleId} by manager #{managerId}.",
                PerformedBy = User.Identity?.Name ?? "LabManager",
                CreatedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);

            TempData["Success"] = $"Sample #{sampleId} approved.";
        }
        catch (DomainException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (NotFoundException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /Samples/RecordResult
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordResult(RecordTestResultDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var alert = await _testResultService.RecordResultAsync(dto, cancellationToken);
            TempData["Success"] = alert is null
                ? $"Compliant result recorded for sample #{dto.SampleId}."
                : $"Non-compliant alert #{alert.Id}: {alert.Message}";
        }
        catch (NotFoundException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    private static DateTime NormalizeToUtc(DateTime input)
    {
        if (input == default)
            return DateTime.UtcNow;

        return input.Kind switch
        {
            DateTimeKind.Utc => input,
            DateTimeKind.Local => input.ToUniversalTime(),
            _ => DateTime.SpecifyKind(input, DateTimeKind.Utc)
        };
    }

    private async Task<SampleSource?> ResolveRequiredSourceAsync(
        SampleCreateViewModel model,
        CancellationToken cancellationToken)
    {
        var custom = model.CustomSourceName?.Trim();
        if (!string.IsNullOrWhiteSpace(custom))
        {
            var existing = await _db.SampleSources.FirstOrDefaultAsync(
                s => s.Name == custom || s.NameAr == custom,
                cancellationToken);

            if (existing is not null)
                return existing;

            var hasArabic = custom.Any(ch => ch >= 0x0600 && ch <= 0x06FF);
            var created = new SampleSource
            {
                Name = custom,
                NameAr = hasArabic ? custom : null,
                Type = "Custom",
                Location = "Field / Lab Intake"
            };

            await _db.SampleSources.AddAsync(created, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            return created;
        }

        if (model.SourceId.HasValue && model.SourceId.Value > 0)
        {
            return await _db.SampleSources
                .FirstOrDefaultAsync(s => s.Id == model.SourceId.Value, cancellationToken);
        }

        return null;
    }

    private async Task<SampleCreateViewModel> BuildCreateViewModelAsync(
        SampleCreateViewModel current,
        CancellationToken cancellationToken)
    {
        var sources = await _db.SampleSources.AsNoTracking().OrderBy(s => s.Id).ToListAsync(cancellationToken);
        var people = await _db.People.AsNoTracking().OrderBy(p => p.Id).ToListAsync(cancellationToken);
        var credentials = await _db.StaffCredentials.AsNoTracking().ToListAsync(cancellationToken);
        var credByPerson = credentials.ToDictionary(c => c.PersonId, c => c);
        var parameters = await _db.TestParameters.AsNoTracking().OrderBy(p => p.Id).ToListAsync(cancellationToken);

        var selectedMap = current.Parameters.ToDictionary(p => p.ParameterId, p => p.Selected);

        current.Sources = sources.Select(s => new SourceOptionItemVm
        {
            Id = s.Id,
            DisplayLabel = CleanSourceName(s)
        }).ToList();

        current.LabUsers = people.Select(p =>
        {
            credByPerson.TryGetValue(p.Id, out var cred);
            var usernameTag = cred is null || string.IsNullOrWhiteSpace(cred.Username)
                ? string.Empty
                : $" ({cred.Username})";
            return new StaffOptionItemVm
            {
                Id = p.Id,
                DisplayLabel = $"{p.FullName}{usernameTag} [#{p.Id}]"
            };
        }).ToList();

        current.Parameters = parameters.Select(p => new ParameterSelectionItemVm
        {
            ParameterId = p.Id,
            Name = p.Name,
            Category = InferCategory(p.Name),
            Unit = p.Unit,
            IsMandatory = p.IsMandatory,
            Selected = selectedMap.TryGetValue(p.Id, out var isSel) ? isSel : p.IsMandatory
        }).ToList();

        return current;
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