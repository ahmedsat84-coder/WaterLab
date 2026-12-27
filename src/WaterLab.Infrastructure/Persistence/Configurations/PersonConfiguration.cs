using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence.Configurations;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("People");

        builder.HasKey(p => p.Id);

        // TPH Discriminator to divided rolles Person
        builder.HasDiscriminator<string>("RoleType")
            .HasValue<Person>(nameof(Person))
            .HasValue<FieldEngineer>(nameof(FieldEngineer))
            .HasValue<Receptionist>(nameof(Receptionist))
            .HasValue<LabAnalyst>(nameof(LabAnalyst))
            .HasValue<LabManager>(nameof(LabManager));
    }
}