using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence.Configurations;

public class TestParameterConfiguration : IEntityTypeConfiguration<TestParameter>
{
    public void Configure(EntityTypeBuilder<TestParameter> builder)
    {
        builder.ToTable("TestParameters");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(p => p.Unit)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(p => p.MinLimit)
            .HasPrecision(18, 4);

        builder.Property(p => p.MaxLimit)
            .HasPrecision(18, 4);
    }
}