using be_rallyhubv2.infrastructure.services;
using be_rallyhubv2.tests.unit.behaviors;
using Microsoft.Extensions.Logging;

namespace be_rallyhubv2.tests.unit.infrastructure;

public class CircuitBreakerTests
{
    private const string Opened = "circuit opened";      // M3
    private const string HalfOpened = "half-open";       // M4
    private const string Closed = "circuit closed";      // M6

    private readonly ManualTimeProvider _time = new();
    private readonly ListLogger<CircuitBreaker> _log = new();

    private CircuitBreaker NewBreaker(int threshold = 5) => new(threshold, TimeSpan.FromSeconds(30), _time, _log);

    private static void Fail(CircuitBreaker breaker, int times)
    {
        for (var i = 0; i < times; i++) breaker.OnFailure();
    }

    private CircuitBreaker OpenBreaker()
    {
        var breaker = NewBreaker();
        Fail(breaker, 5);
        return breaker;
    }

    private CircuitBreaker HalfOpenBreaker()
    {
        var breaker = OpenBreaker();
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.True(breaker.TryEnter());
        return breaker;
    }

    private int Count(string text) => _log.Entries.Count(e => e.Message.Contains(text));
    private int IndexOf(string text) => _log.Entries.FindIndex(e => e.Message.Contains(text));

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T01")]
    public void Opens_after_threshold_consecutive_failures()
    {
        var breaker = NewBreaker();

        Fail(breaker, 4);
        Assert.Equal(CircuitState.Closed, breaker.State);
        Assert.True(breaker.TryEnter());

        breaker.OnFailure();
        Assert.Equal(CircuitState.Open, breaker.State);
        Assert.False(breaker.TryEnter());
        Assert.Single(_log.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains(Opened));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T02")]
    public void A_success_resets_the_failure_count()
    {
        var breaker = NewBreaker();

        Fail(breaker, 4);
        breaker.OnSuccess();
        Fail(breaker, 4);

        Assert.Equal(CircuitState.Closed, breaker.State);
        Assert.Equal(0, Count(Opened));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T03")]
    public void After_break_only_one_trial_call_is_let_through()
    {
        var breaker = OpenBreaker();

        _time.Advance(TimeSpan.FromSeconds(29));
        Assert.False(breaker.TryEnter());

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(breaker.TryEnter());
        Assert.Equal(CircuitState.HalfOpen, breaker.State);
        Assert.Equal(1, Count(HalfOpened));
        Assert.False(breaker.TryEnter());
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T04")]
    public void Successful_trial_closes_the_circuit()
    {
        var breaker = HalfOpenBreaker();

        breaker.OnSuccess();

        Assert.Equal(CircuitState.Closed, breaker.State);
        Assert.Equal(1, Count(Closed));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T04")]
    public void Failed_trial_opens_the_circuit_for_another_break()
    {
        var breaker = HalfOpenBreaker();

        breaker.OnFailure();

        Assert.Equal(CircuitState.Open, breaker.State);
        Assert.Equal(2, Count(Opened));
        Assert.True(IndexOf(HalfOpened) < _log.Entries.FindLastIndex(e => e.Message.Contains(Opened)));
        _time.Advance(TimeSpan.FromSeconds(29));
        Assert.False(breaker.TryEnter());
        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(breaker.TryEnter());
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T05")]
    public void Abandoned_trial_lets_the_next_call_try_immediately()
    {
        var breaker = HalfOpenBreaker();

        breaker.OnAbandoned();

        Assert.True(breaker.TryEnter());
        Assert.Equal(CircuitState.HalfOpen, breaker.State);
        Assert.Equal(1, Count(Opened));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T06")]
    public void Late_success_does_not_close_an_open_circuit()
    {
        var breaker = OpenBreaker();

        breaker.OnSuccess();

        Assert.Equal(CircuitState.Open, breaker.State);
        Assert.False(breaker.TryEnter());
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T07")]
    public void Blocked_calls_write_no_log()
    {
        var breaker = OpenBreaker();
        var before = _log.Entries.Count;

        for (var i = 0; i < 100; i++) Assert.False(breaker.TryEnter());

        Assert.Equal(before, _log.Entries.Count);
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T08")]
    public async Task Concurrent_callers_get_only_one_trial()
    {
        var breaker = OpenBreaker();
        _time.Advance(TimeSpan.FromSeconds(30));
        using var barrier = new Barrier(20);

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Factory.StartNew(() =>
        {
            barrier.SignalAndWait();   // 20 luồng cùng xuất phát một lúc
            return breaker.TryEnter();
        }, TaskCreationOptions.LongRunning)));

        Assert.Equal(1, results.Count(allowed => allowed));
        Assert.Equal(1, Count(HalfOpened));
    }
}