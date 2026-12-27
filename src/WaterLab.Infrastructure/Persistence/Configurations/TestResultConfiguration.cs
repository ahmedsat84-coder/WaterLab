using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence.Configurations;

public class TestResultConfiguration : IEntityTypeConfiguration<TestResult>
{
    public void Configure(EntityTypeBuilder<TestResult> builder)
    {
        builder.ToTable("TestResults");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.MeasuredValue)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(r => r.IsCompliant)
            .IsRequired();

        builder.HasOne(r => r.Parameter)
            .WithMany()
            .HasForeignKey(r => r.ParameterId)
            .OnDelete(DeleteBehavior.Restrict);

        // prevent repeat parameter to same sample
        builder.HasIndex(r => new { r.SampleId, r.ParameterId })
            .IsUnique();
    }
}