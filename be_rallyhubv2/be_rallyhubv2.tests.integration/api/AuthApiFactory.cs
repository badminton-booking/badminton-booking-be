using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

// Google giả: token có dạng "subject|email|true" để mỗi test tự quyết định danh tính.
public sealed class FakeGoogleTokenVerifier : IGoogleTokenVerifier
{
    public Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        var parts = idToken.Split('|');

        return Task.FromResult(parts.Length == 3
            ? new GoogleIdentity(parts[0], parts[1], bool.Parse(parts[2]), "Nguoi Dung Google", null)
            : null);
    }
}

public class AuthApiFactory : ApiFactory
{
    public const string AdminEmail = "admin@rallyhub.test";
    public const string AdminPassword = "Admin-password-123";

    protected override Dictionary<string, string> Settings()
    {
        var settings = base.Settings();
        settings["BootstrapAdmin:Email"] = AdminEmail;
        settings["BootstrapAdmin:Password"] = AdminPassword;
        return settings;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
            services.AddSingleton<IGoogleTokenVerifier, FakeGoogleTokenVerifier>());
    }

    public async Task<User> AddUserAsync(string email, string? password, UserStatus status)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var roleId = await db.Set<Role>().Where(r => r.RoleKey == RoleKey.Customer).Select(r => r.Id).SingleAsync();

        var user = new User
        {
            Email = email,
            PasswordHash = password is null ? null : hasher.Hash(password),
            Status = status,
            Profile = new UserProfile { FullName = "Test User" },
            UserRoles = { new UserRole { RoleId = roleId } }
        };
        db.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}