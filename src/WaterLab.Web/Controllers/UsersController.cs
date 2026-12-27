using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;
using WaterLab.Infrastructure.Persistence;
using WaterLab.Web.Models;

namespace WaterLab.Web.Controllers;

[Authorize(Roles = "LabManager")]
public class UsersController : Controller
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<string> _passwordHasher;

    public UsersController(AppDbContext context, IPasswordHasher<string> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var people = await _context.People
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var credentials = await _context.StaffCredentials
            .AsNoTracking()
            .ToDictionaryAsync(c => c.PersonId, cancellationToken);

        var rows = people.Select(p =>
        {
            credentials.TryGetValue(p.Id, out var cred);
            return new StaffAccountRow
            {
                Id = p.Id,
                FullName = p.FullName,
                Username = cred?.Username ?? p.UserId,
                Role = ResolveRole(p),
                Status = (cred?.IsActive ?? true) ? "Active" : "Inactive"
            };
        }).ToList();

        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string fullName,
        string username,
        string role,
        string? password = null,
        string? phone = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(username))
        {
            TempData["StatusMessage"] = "Full name and username are required.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedUser = username.Trim().ToLowerInvariant();
        var exists = await _context.StaffCredentials
            .AnyAsync(c => c.Username == normalizedUser, cancellationToken);

        if (exists)
        {
            TempData["StatusMessage"] = $"Username '{normalizedUser}' already exists.";
            return RedirectToAction(nameof(Index));
        }

        var normalizedRole = string.IsNullOrWhiteSpace(role) ? "LabAnalyst" : role.Trim();
        Person person = CreatePersonByRole(normalizedRole);
        person.FullName = fullName.Trim();
        person.Phone = phone?.Trim() ?? string.Empty;
        person.UserId = normalizedUser;

        var initialPassword = string.IsNullOrWhiteSpace(password) ? "WaterLab@123" : password.Trim();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await _context.People.AddAsync(person, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var credential = new StaffCredential
        {
            PersonId = person.Id,
            Username = normalizedUser,
            PasswordHash = _passwordHasher.HashPassword(normalizedUser, initialPassword),
            IsActive = true
        };

        await _context.StaffCredentials.AddAsync(credential, cancellationToken);

        _context.AuditLogs.Add(new AuditLog
        {
            EntityName = "StaffCredential",
            EntityId = person.Id.ToString(),
            Action = "Create",
            Details = $"Created user '{normalizedUser}' ({person.FullName}) with role '{normalizedRole}'.",
            PerformedBy = User.Identity?.Name ?? "LabManager",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = $"Added staff account for {person.FullName} ({normalizedUser}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int id,
        string fullName,
        string role,
        string? newPassword = null,
        CancellationToken cancellationToken = default)
    {
        var person = await _context.People
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (person is null)
        {
            TempData["StatusMessage"] = "Staff account not found.";
            return RedirectToAction(nameof(Index));
        }

        var credential = await _context.StaffCredentials
            .FirstOrDefaultAsync(c => c.PersonId == id, cancellationToken);

        var username = credential?.Username ?? person.UserId;
        var isPrimaryManager = string.Equals(username, "ahmed.m", StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            person.FullName = fullName.Trim();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        bool passwordChanged = false;
        if (credential is not null && !string.IsNullOrWhiteSpace(newPassword))
        {
            credential.PasswordHash = _passwordHasher.HashPassword(username, newPassword.Trim());
            passwordChanged = true;
        }

        var targetRole = isPrimaryManager ? "LabManager" : (string.IsNullOrWhiteSpace(role) ? ResolveRole(person) : role.Trim());

        _context.AuditLogs.Add(new AuditLog
        {
            EntityName = "StaffCredential",
            EntityId = id.ToString(),
            Action = passwordChanged ? "UpdateAndResetPassword" : "Update",
            Details = $"Updated '{username}' (FullName='{person.FullName}', Role='{targetRole}', PasswordReset={passwordChanged}).",
            PerformedBy = User.Identity?.Name ?? "LabManager",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["StatusMessage"] = passwordChanged
            ? $"Updated account and reset password for {person.FullName}."
            : $"Updated account for {person.FullName}.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id, CancellationToken cancellationToken = default)
    {
        var person = await _context.People
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (person is null)
            return RedirectToAction(nameof(Index));

        var credential = await _context.StaffCredentials
            .FirstOrDefaultAsync(c => c.PersonId == id, cancellationToken);

        var username = credential?.Username ?? person.UserId;
        if (string.Equals(username, "ahmed.m", StringComparison.OrdinalIgnoreCase))
        {
            TempData["StatusMessage"] = "Cannot deactivate the primary Lab Manager account (ahmed.m).";
            return RedirectToAction(nameof(Index));
        }

        if (credential is not null)
        {
            credential.IsActive = !credential.IsActive;
            var newStatus = credential.IsActive ? "Active" : "Inactive";

            _context.AuditLogs.Add(new AuditLog
            {
                EntityName = "StaffCredential",
                EntityId = id.ToString(),
                Action = "ToggleStatus",
                Details = $"Changed status of '{username}' to {newStatus}.",
                PerformedBy = User.Identity?.Name ?? "LabManager",
                CreatedAtUtc = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);
            TempData["StatusMessage"] = $"Updated status for {person.FullName} to {newStatus}.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var person = await _context.People
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (person is null)
            return RedirectToAction(nameof(Index));

        var credential = await _context.StaffCredentials
            .FirstOrDefaultAsync(c => c.PersonId == id, cancellationToken);

        var username = credential?.Username ?? person.UserId;
        if (string.Equals(username, "ahmed.m", StringComparison.OrdinalIgnoreCase))
        {
            TempData["StatusMessage"] = "Cannot delete the primary Lab Manager account (ahmed.m).";
            return RedirectToAction(nameof(Index));
        }

        if (credential is not null)
        {
            _context.StaffCredentials.Remove(credential);
        }

        _context.People.Remove(person);

        _context.AuditLogs.Add(new AuditLog
        {
            EntityName = "StaffCredential",
            EntityId = id.ToString(),
            Action = "Delete",
            Details = $"Deleted staff account '{username}' ({person.FullName}).",
            PerformedBy = User.Identity?.Name ?? "LabManager",
            CreatedAtUtc = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);

        TempData["StatusMessage"] = $"Deleted account for {person.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    private static Person CreatePersonByRole(string role) => role switch
    {
        "LabManager" => new LabManager(),
        "Receptionist" => new Receptionist(),
        "FieldEngineer" => new FieldEngineer(),
        _ => new LabAnalyst()
    };

    private static string ResolveRole(Person person) => person switch
    {
        LabManager => "LabManager",
        Receptionist => "Receptionist",
        FieldEngineer => "FieldEngineer",
        LabAnalyst => "LabAnalyst",
        _ => "LabAnalyst"
    };
}