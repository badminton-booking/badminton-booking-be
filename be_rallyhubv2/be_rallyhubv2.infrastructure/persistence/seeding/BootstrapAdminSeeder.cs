using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.seeding;

public static class BootstrapAdminSeeder
{
    public static async Task EnsureAsync(AppDbContext dbContext, IPasswordHasher passwordHasher, string? email,
        string? password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;
        
        var normalizedEmail = email.Trim().ToLowerInvariant();
        
        if(await dbContext.Users.IgnoreQueryFilters().AnyAsync(x => x.Email == normalizedEmail, ct))
            return;
        
        var adminRole = await dbContext.Roles.SingleAsync(x => x.RoleKey == RoleKey.Admin, ct);

        dbContext.Users.Add(
            new User
            {
                Email = normalizedEmail,
                PasswordHash = passwordHasher.Hash(password),
                Status = UserStatus.Verified,
                EmailVerifiedAt = DateTimeOffset.UtcNow,
                Profile = new UserProfile { FullName = "Ông Trùm!!!" },
                UserRoles = { new UserRole { RoleId = adminRole.Id } },
            });
        
        await dbContext.SaveChangesAsync(ct); 

    }
    
}