using System.Diagnostics;
using System.Text.Json;
using be_rallyhubv2.infrastructure.services;
using be_rallyhubv2.tests.unit.behaviors;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace be_rallyhubv2.tests.unit.infrastructure;

public class RedisGuardTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly ListLogger<RedisGuard> _log = new();

    private RedisGuard NewGuard(int threshold = 5, int timeoutMs = 1000, TimeProvider? time = null)
        => new(Options.Create(new RedisOptions { FailureThreshold = threshold, OperationTimeoutMs = timeoutMs }),
            time ?? _time, _log);

    private static Task<string> Down(CancellationToken _)
        => throw new RedisConnectionException(ConnectionFailureType.UnableToConnect, "down");

    private static async Task<string> Forever(CancellationToken token)
    {
        await Task.Delay(Timeout.Infinite, token);
        return "never";
    }

    private int Count(string text) => _log.Entries.Count(e => e.Message.Contains(text));

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T09")]
    public async Task Redis_errors_are_wrapped_and_counted()
    {
        var guard = NewGuard();

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<RedisUnavailableException>(() => guard.ExecuteAsync(Down, default));

        Assert.Equal(CircuitState.Open, guard.State);
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T09")]
    public async Task Other_errors_are_rethrown_and_not_counted()
    {
        var guard = NewGuard();

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<JsonException>(() => guard.ExecuteAsync<string>(_ => throw new JsonException("bad"), default));

        Assert.Equal(CircuitState.Closed, guard.State);
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T10")]
    public async Task Slow_call_times_out_as_a_redis_failure()
    {
        var guard = NewGuard(timeoutMs: 100, time: TimeProvider.System);
        var watch = Stopwatch.StartNew();

        await Assert.ThrowsAsync<RedisUnavailableException>(() => guard.ExecuteAsync(Forever, default));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"took {watch.Elapsed}");
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T11")]
    public async Task Cancelled_trial_is_not_counted_and_next_call_tries_again()
    {
        var guard = NewGuard(threshold: 1);
        await Assert.ThrowsAsync<RedisUnavailableException>(() => guard.ExecuteAsync(Down, default));
        _time.Advance(TimeSpan.FromSeconds(30));

        using var cts = new CancellationTokenSource();
        var trial = guard.ExecuteAsync(Forever, cts.Token);
        cts.Cancel();//treo và bị hủy => half open -> open
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => trial);

        Assert.Equal(1, Count("circuit opened"));
        Assert.Equal("ok", await guard.ExecuteAsync(_ => Task.FromResult("ok"), default));//gọi lại thành công -> halfopen -> sang closed
        //OnAbandoned giữ openedAt như cũ nên 30s đã trôi qua
        Assert.Equal(CircuitState.Closed, guard.State);
        Assert.Equal(1, Count("circuit closed"));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T12")]
    public async Task Threshold_comes_from_options()
    {
        var guard = NewGuard(threshold: 3);

        await Assert.ThrowsAsync<RedisUnavailableException>(() => guard.ExecuteAsync(Down, default));
        await Assert.ThrowsAsync<RedisUnavailableException>(() => guard.ExecuteAsync(Down, default));
        Assert.Equal(CircuitState.Closed, guard.State);

        await Assert.ThrowsAsync<RedisUnavailableException>(() => guard.ExecuteAsync(Down, default));
        Assert.Equal(CircuitState.Open, guard.State);
        Assert.Equal(1, Count("circuit opened"));
    }
}