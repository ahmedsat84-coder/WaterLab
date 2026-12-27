using Microsoft.EntityFrameworkCore;
using WaterLab.Domain.Entities;

namespace WaterLab.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        Func<string, string, string> hashPassword,
        CancellationToken cancellationToken = default)
    {
        const string username = "ahmed.m";

        var existingCredential = await context.StaffCredentials
            .FirstOrDefaultAsync(c => c.Username == username, cancellationToken);

        if (existingCredential is not null)
            return;

        var manager = await context.LabManagers
            .FirstOrDefaultAsync(m => m.UserId == username, cancellationToken);

        if (manager is null)
        {
            manager = new LabManager
            {
                FullName = "Ahmed",
                Phone = string.Empty,
                UserId = username
            };
            await context.LabManagers.AddAsync(manager, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        var credential = new StaffCredential
        {
            PersonId = manager.Id,
            Username = username,
            PasswordHash = hashPassword(username, "WaterLab@123"),
            IsActive = true
        };

        await context.StaffCredentials.AddAsync(credential, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}