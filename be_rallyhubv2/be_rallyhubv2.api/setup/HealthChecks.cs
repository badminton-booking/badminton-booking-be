using be_rallyhubv2.infrastructure.persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace be_rallyhubv2.setup;

public sealed class PostgresHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = new CancellationToken())
    => await db.Database.CanConnectAsync(cancellationToken)
        ? HealthCheckResult.Healthy()
        : HealthCheckResult.Unhealthy("Can't connect to database");
}

public sealed class RedisHealthCheck(IConnectionMultiplexer redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var latency = await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"PING: {latency.TotalMilliseconds: 0} ms");
        }
        catch (Exception e)
        {
            //Redis lỗi không làm app ngừng nhận request: chạy bằng DB(R8)
            return HealthCheckResult.Degraded("Can't reach Redis, app is running on database only", e);
        }
    }
}

public static class HealthCheckExtensions
{
    private const string ReadyTag = "ready";

    public static IServiceCollection AddApiHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: new[] { ReadyTag })
            .AddCheck<RedisHealthCheck>("redis", tags: new[] { ReadyTag });

        return services;
    }

    public static IEndpointRouteBuilder MapApiHealthChecks(this IEndpointRouteBuilder app)
    {
        //live: tiến trình còn sống -> hệ thống triển khai dùng để quyết định có khởi động lại app không
        //ready: DB bắt buộc (lỗi -> 503); Redis lỗi chỉ Degraded (vẫn 200) vì app chạy tiếp bằng DB
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .DisableRateLimiting()
            .AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) })
            .DisableRateLimiting()
            .AllowAnonymous();
        return app;
    }
}