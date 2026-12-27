using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Sample> Samples => Set<Sample>();
    public DbSet<SampleSource> SampleSources => Set<SampleSource>();
    public DbSet<TestParameter> TestParameters => Set<TestParameter>();
    public DbSet<TestResult> TestResults => Set<TestResult>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Person and derived role entities
    public DbSet<Person> People => Set<Person>();
    public DbSet<FieldEngineer> FieldEngineers => Set<FieldEngineer>();
    public DbSet<Receptionist> Receptionists => Set<Receptionist>();
    public DbSet<LabAnalyst> LabAnalysts => Set<LabAnalyst>();
    public DbSet<LabManager> LabManagers => Set<LabManager>();

    // Authentication and account status table
    public DbSet<StaffCredential> StaffCredentials => Set<StaffCredential>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<StaffCredential>(entity =>
        {
            entity.HasIndex(x => x.Username).IsUnique();
            entity.HasIndex(x => x.PersonId).IsUnique();

            entity.HasOne<Person>()
                .WithMany()
                .HasForeignKey(x => x.PersonId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Enforce one result row per (SampleId, ParameterId) pair
        modelBuilder.Entity<TestResult>(entity =>
        {
            entity.HasIndex(r => new { r.SampleId, r.ParameterId }).IsUnique();

            // Store measured values with two decimal places in PostgreSQL
            entity.Property(r => r.MeasuredValue).HasColumnType("numeric(18,2)");
        });

        // Align parameter limit precision with two decimal places
        modelBuilder.Entity<TestParameter>(entity =>
        {
            entity.Property(p => p.MinLimit).HasColumnType("numeric(18,2)");
            entity.Property(p => p.MaxLimit).HasColumnType("numeric(18,2)");
        });

        // Index audit records by timestamp for fast trail retrieval
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(a => a.CreatedAtUtc);
        });
    }
}