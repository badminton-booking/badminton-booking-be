using System.Collections.Concurrent;
using System.Diagnostics;
using be_rallyhubv2.application.common;
using be_rallyhubv2.infrastructure;
using be_rallyhubv2.infrastructure.services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Testcontainers.Redis;

namespace be_rallyhubv2.tests.integration.infrastructure;

// Logger an toàn đa luồng: sự kiện mất kết nối bắn từ thread của thư viện Redis
public sealed class CapturingLogger<T> : ILogger<T>
{
    private readonly ConcurrentQueue<(LogLevel Level, string Message)> _entries = new();
    public IReadOnlyList<(LogLevel Level, string Message)> Entries => _entries.ToArray();

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => _entries.Enqueue((logLevel, formatter(state, exception)));
    public bool IsEnabled(LogLevel logLevel) => true;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
}

public class RedisOutageTests
{
    private static async Task<(RedisContainer Redis, ServiceProvider Services, CapturingLogger<RedisGuard> Log)> StartAsync()
    {
        var redis = new RedisBuilder().WithImage("redis:7").Build();
        await redis.StartAsync();

        var log = new CapturingLogger<RedisGuard>();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Redis:BreakSeconds"] = "2" })
            .Build());
        services.AddRedis(redis.GetConnectionString());
        services.AddSingleton<ILogger<RedisGuard>>(log);   // đăng ký sau cùng nên thắng logger mặc định

        return (redis, services.BuildServiceProvider(), log);
    }

    private static async Task<TimeSpan> TimeAsync(Func<Task> action)
    {
        var watch = Stopwatch.StartNew();
        await action();
        return watch.Elapsed;
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T18"), Trait("Spec", "TDD-PLATFORM-001/T19")]
    public async Task Hung_redis_opens_the_circuit_then_recovers()
    {
        var (redis, services, log) = await StartAsync();
        await using var _ = redis;
        await using var __ = services;
        var cache = services.GetRequiredService<ICacheService>();
        var guard = services.GetRequiredService<RedisGuard>();
        await cache.SetAsync("k", "v", TimeSpan.FromMinutes(1), default);

        // T18: treo
        await redis.PauseAsync();
        for (var i = 1; i <= 2; i++)   // ngưỡng mặc định 2 lỗi, mỗi lỗi chờ tối đa 0,5 s
        {
            var took = await TimeAsync(async () => Assert.Null(await cache.GetAsync<string>("k", default)));
            Assert.True(took <= TimeSpan.FromSeconds(1), $"call {i}: {took}");
        }
        var blocked = await TimeAsync(async () => Assert.Null(await cache.GetAsync<string>("k", default)));
        Assert.True(blocked < TimeSpan.FromMilliseconds(50), $"blocked call: {blocked}");
        Assert.Equal(CircuitState.Open, guard.State);

        // T19: hồi phục
        await redis.UnpauseAsync();
        await Task.Delay(TimeSpan.FromSeconds(30));
        await cache.SetAsync("k2", "v2", TimeSpan.FromMinutes(1), default);   // lệnh thử
        Assert.Equal("v2", await cache.GetAsync<string>("k2", default));
        Assert.Equal(CircuitState.Closed, guard.State);

        var messages = log.Entries.Select(e => e.Message).ToList();
        Assert.True(messages.FindIndex(m => m.Contains("half-open")) < messages.FindIndex(m => m.Contains("circuit closed")));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T20")]
    public async Task Stopped_redis_fails_fast_and_logs_connection_failure()
    {
        var (redis, services, log) = await StartAsync();
        await using var _ = redis;
        await using var __ = services;
        var cache = services.GetRequiredService<ICacheService>();
        await cache.SetAsync("k", "v", TimeSpan.FromMinutes(1), default);   // nối thành công trước

        await redis.StopAsync();
        // Chờ thư viện phát hiện mất kết nối (M2), tối đa 5 giây
        for (var i = 0; i < 50 && !log.Entries.Any(e => e.Level == LogLevel.Warning && e.Message.Contains("connection failed")); i++)
            await Task.Delay(100);
        Assert.Contains(log.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("connection failed"));

        var took = await TimeAsync(async () => Assert.Null(await cache.GetAsync<string>("k", default)));
        Assert.True(took < TimeSpan.FromMilliseconds(500), $"took {took}");   // FailFast: không xếp hàng chờ 1 giây
    }
}