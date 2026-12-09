using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.persistence;
using Carter;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

public class SecurityApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<ICarterModule, SecurityTestModule>());
    }

    // Client không tự giữ cookie: mỗi test tự gắn đúng cookie nó muốn.
    public HttpClient CreateBareClient()
        => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    public async Task<(Guid UserId, string AccessToken)> CreateUserAsync(
        RoleKey role, UserStatus status = UserStatus.Verified)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();

        var user = new User { Email = $"{Guid.NewGuid():N}@example.com", Status = status };
        var roleId = await db.Set<Role>().Where(r => r.RoleKey == role).Select(r => r.Id).SingleAsync();
        db.Add(user);
        db.Add(new UserRole { UserId = user.Id, RoleId = roleId });
        await db.SaveChangesAsync();

        return (user.Id, tokens.CreateAccessToken(user.Id, new[] { role.ToString().ToUpperInvariant() }));
    }
}