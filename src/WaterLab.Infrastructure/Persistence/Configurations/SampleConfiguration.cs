using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence.Configurations;

public class SampleConfiguration : IEntityTypeConfiguration<Sample>
{
    public void Configure(EntityTypeBuilder<Sample> builder)
    {
        builder.ToTable("Samples");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.SampleCode)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(s => s.SampleCode)
            .IsUnique();

        builder.Property(s => s.CollectionTime)
            .IsRequired();

        builder.Property(s => s.ConditionVerified)
            .IsRequired();

        builder.Property(s => s.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // Source (1 -> Many)
        builder.HasOne(s => s.Source)
            .WithMany()
            .HasForeignKey(s => s.SourceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Staff / Person relations (4 -> Many on Samples)
        builder.HasOne(s => s.ReceivedBy)
            .WithMany()
            .HasForeignKey(s => s.ReceivedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.AssignedAnalyst)
            .WithMany()
            .HasForeignKey(s => s.AssignedAnalystId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.CollectedBy)
            .WithMany()
            .HasForeignKey(s => s.CollectedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.ApprovedBy)
            .WithMany()
            .HasForeignKey(s => s.ApprovedById)
            .OnDelete(DeleteBehavior.Restrict);

        // TestResults (1 -> Many)
        builder.HasMany(s => s.TestResults)
            .WithOne(r => r.Sample)
            .HasForeignKey(r => r.SampleId)
            .OnDelete(DeleteBehavior.Cascade);

        // Alerts (1 -> Many) mapped to SampleId navigation property on Alert
        builder.HasMany(s => s.Alerts)
            .WithOne(a => a.Sample)
            .HasForeignKey(a => a.SampleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}