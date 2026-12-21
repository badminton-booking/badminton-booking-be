using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace be_rallyhubv2.tests.integration.api;

// Chạy API thật trong bộ nhớ, dùng PostgreSQL và Redis thật trong Docker.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    protected readonly PostgreSqlContainer Postgres = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
    protected readonly RedisContainer Redis = new RedisBuilder().WithImage("redis:7").Build();

    public async Task InitializeAsync()
    {
        await Postgres.StartAsync();
        await Redis.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Postgres.DisposeAsync();
        await Redis.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        foreach (var (key, value) in Settings())
            builder.UseSetting(key, value);
    }

    protected virtual Dictionary<string, string> Settings() => new()
    {
        ["Cors:AllowedOrigins:0"] = "http://localhost:3000",
        ["ConnectionStrings:Postgres"] = Postgres.GetConnectionString(),
        ["ConnectionStrings:Redis"] = Redis.GetConnectionString(),
        ["Jwt:Issuer"] = "rallyhub-test",
        ["Jwt:Audience"] = "rallyhub-test-clients",
        ["Jwt:SigningKey"] = "test-signing-key-test-signing-key-123456",
        ["PasswordHashing:Pepper"] = "test-pepper-test-pepper",
        ["PasswordHashing:Iterations"] = "10000",
        ["Mail:Host"] = "localhost",
        ["Mail:Port"] = "1025",
        ["Mail:UseSsl"] = "false",
        ["Mail:FromAddress"] = "no-reply@rallyhub.test",
        ["Mail:DisplayName"] = "RallyHub",
        ["Cloudinary:CloudName"] = "test",
        ["Cloudinary:ApiKey"] = "test",
        ["Cloudinary:ApiSecret"] = "test",
        ["RateLimiting:GlobalPerMinute"] = "100000",
        ["RateLimiting:AuthPerMinute"] = "100000"
    };
}