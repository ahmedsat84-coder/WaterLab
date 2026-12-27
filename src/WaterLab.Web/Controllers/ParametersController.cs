using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;

namespace WaterLab.Web.Controllers;

[Authorize]
public class ParametersController : Controller
{
    private readonly AppDbContext _db;

    public ParametersController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Parameters?tab=parameters|sources
    [HttpGet]
    public async Task<IActionResult> Index(string tab = "parameters", CancellationToken cancellationToken = default)
    {
        var parameters = await _db.TestParameters
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        var sources = await _db.SampleSources
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);

        ViewBag.ActiveTab = string.Equals(tab, "sources", StringComparison.OrdinalIgnoreCase)
            ? "sources"
            : "parameters";
        ViewBag.Sources = sources;

        return View(parameters);
    }

    // POST: /Parameters/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string name,
        string unit,
        decimal minLimit,
        decimal maxLimit,
        bool isMandatory = false,
        CancellationToken cancellationToken = default)
    {
        var cleanName = name?.Trim();
        var cleanUnit = unit?.Trim();

        if (string.IsNullOrWhiteSpace(cleanName) || string.IsNullOrWhiteSpace(cleanUnit))
        {
            TempData["Error"] = "Parameter name and unit are required.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        // Round limits to two decimal places before persistence
        var roundedMin = Math.Round(minLimit, 2, MidpointRounding.AwayFromZero);
        var roundedMax = Math.Round(maxLimit, 2, MidpointRounding.AwayFromZero);

        if (roundedMin > roundedMax)
        {
            TempData["Error"] = "Minimum limit cannot be greater than maximum limit.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        var entity = new TestParameter
        {
            Name = cleanName,
            Unit = cleanUnit,
            MinLimit = roundedMin,
            MaxLimit = roundedMax,
            IsMandatory = isMandatory
        };

        await _db.TestParameters.AddAsync(entity, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        _db.AuditLogs.Add(new AuditLog
        {
            EntityName = "TestParameter",
            EntityId = entity.Id.ToString(),
            Action = "Create",
            Details = $"Created parameter '{entity.Name}' ({entity.Unit}) with limits {roundedMin:0.00} - {roundedMax:0.00}, Mandatory={isMandatory}.",
            PerformedBy = User.Identity?.Name ?? "LabManager",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        TempData["Success"] = $"Added parameter '{entity.Name}'.";
        return RedirectToAction(nameof(Index), new { tab = "parameters" });
    }

    // POST: /Parameters/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        string name,
        string unit,
        decimal minLimit,
        decimal maxLimit,
        bool isMandatory = false,
        CancellationToken cancellationToken = default)
    {
        var param = await _db.TestParameters.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (param is null)
        {
            TempData["Error"] = "Parameter not found.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        var cleanName = name?.Trim();
        var cleanUnit = unit?.Trim();
        if (string.IsNullOrWhiteSpace(cleanName) || string.IsNullOrWhiteSpace(cleanUnit))
        {
            TempData["Error"] = "Parameter name and unit are required.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        // Round limits to two decimal places before persistence
        var roundedMin = Math.Round(minLimit, 2, MidpointRounding.AwayFromZero);
        var roundedMax = Math.Round(maxLimit, 2, MidpointRounding.AwayFromZero);

        if (roundedMin > roundedMax)
        {
            TempData["Error"] = "Minimum limit cannot be greater than maximum limit.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        param.Name = cleanName;
        param.Unit = cleanUnit;
        param.MinLimit = roundedMin;
        param.MaxLimit = roundedMax;
        param.IsMandatory = isMandatory;

        _db.AuditLogs.Add(new AuditLog
        {
            EntityName = "TestParameter",
            EntityId = param.Id.ToString(),
            Action = "Update",
            Details = $"Updated parameter '{param.Name}' ({param.Unit}) limits to {roundedMin:0.00} - {roundedMax:0.00}, Mandatory={isMandatory}.",
            PerformedBy = User.Identity?.Name ?? "LabManager",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        TempData["Success"] = $"Updated parameter '{param.Name}'.";
        return RedirectToAction(nameof(Index), new { tab = "parameters" });
    }

    // POST: /Parameters/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var param = await _db.TestParameters.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (param is null)
        {
            TempData["Error"] = "Parameter not found.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        var hasResults = await _db.TestResults.AnyAsync(r => r.ParameterId == id, cancellationToken);
        if (hasResults)
        {
            TempData["Error"] = $"Cannot remove '{param.Name}' because it has recorded test results.";
            return RedirectToAction(nameof(Index), new { tab = "parameters" });
        }

        _db.TestParameters.Remove(param);

        _db.AuditLogs.Add(new AuditLog
        {
            EntityName = "TestParameter",
            EntityId = param.Id.ToString(),
            Action = "Delete",
            Details = $"Removed parameter '{param.Name}'.",
            PerformedBy = User.Identity?.Name ?? "LabManager",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        TempData["Success"] = $"Removed parameter '{param.Name}'.";
        return RedirectToAction(nameof(Index), new { tab = "parameters" });
    }

    // POST: /Parameters/DeleteSource
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSource(int id, CancellationToken cancellationToken = default)
    {
        var source = await _db.SampleSources.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (source is null)
        {
            TempData["Error"] = "Sample source not found.";
            return RedirectToAction(nameof(Index), new { tab = "sources" });
        }

        var inUse = await _db.Samples.AnyAsync(s => s.SourceId == id, cancellationToken);
        if (inUse)
        {
            TempData["Error"] = $"Cannot remove source '{source.Name}' because it is linked to existing samples.";
            return RedirectToAction(nameof(Index), new { tab = "sources" });
        }

        _db.SampleSources.Remove(source);
        await _db.SaveChangesAsync(cancellationToken);

        TempData["Success"] = $"Removed sample source '{source.Name}'.";
        return RedirectToAction(nameof(Index), new { tab = "sources" });
    }
}