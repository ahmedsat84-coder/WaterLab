using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence.Configurations;

public class SampleSourceConfiguration : IEntityTypeConfiguration<SampleSource>
{
    public void Configure(EntityTypeBuilder<SampleSource> builder)
    {
        builder.ToTable("SampleSources");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(s => s.Type)
            .HasMaxLength(80);

        builder.Property(s => s.Location)
            .HasMaxLength(200);
    }
}