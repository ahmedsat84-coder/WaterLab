using WaterLab.Domain.Common;

namespace WaterLab.Domain.Entities;

public class AuditLog : BaseEntity
{
    // Entity type name (e.g., Sample, TestResult, StaffCredential)
    public string EntityName { get; set; } = string.Empty;

    // Target record identifier
    public string EntityId { get; set; } = string.Empty;

    // Action performed (e.g., Create, Update, Upsert, Approve, ResetPassword, ToggleStatus, Delete)
    public string Action { get; set; } = string.Empty;

    // Human-readable summary of the change
    public string? Details { get; set; }

    // Username of the staff member who performed the action
    public string PerformedBy { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}