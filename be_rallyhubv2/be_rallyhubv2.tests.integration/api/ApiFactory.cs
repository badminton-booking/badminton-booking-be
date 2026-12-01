using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace be_rallyhubv2.tests.integration.api;

// Chạy API thật trong bộ nhớ, dùng PostgreSQL và Redis thật trong Docker.
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
    private readonly RedisContainer _redis = new RedisBuilder().WithImage("redis:7").Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await _redis.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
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
        ["ConnectionStrings:Postgres"] = _postgres.GetConnectionString(),
        ["ConnectionStrings:Redis"] = _redis.GetConnectionString(),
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