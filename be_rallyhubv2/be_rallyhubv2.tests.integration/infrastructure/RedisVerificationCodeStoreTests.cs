using be_rallyhubv2.application.common;
using be_rallyhubv2.infrastructure;
using be_rallyhubv2.tests.integration.api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace be_rallyhubv2.tests.integration.infrastructure;

public sealed class VerificationStoreFixture : IAsyncLifetime
{
    private readonly RedisContainer _container = new RedisBuilder().WithImage("redis:7").Build();
    private ServiceProvider _services = null!;

    public AdvanceableTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);
    public IVerificationCodeStore Store => _services.GetRequiredService<IVerificationCodeStore>();
    public IDatabase Redis => _services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<TimeProvider>(Time); // trước AddRedis, vì AddRedis dùng TryAddSingleton
        services.AddRedis(_container.GetConnectionString());
        _services = services.BuildServiceProvider();
    }

    public Task StopRedisAsync() => _container.StopAsync();

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _container.DisposeAsync();
    }
}

// T13, T17, T18 và phần Attempt của T14, T15, T19, T20: bổ sung khi có AttemptAsync
public class RedisVerificationCodeStoreTests(VerificationStoreFixture fixture) : IClassFixture<VerificationStoreFixture>
{
    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private Task<IssueOutcome> IssueAsync(string email, string hash) => fixture.Store.IssueAsync(email, hash, default);

    private async Task<string?> FieldAsync(string email, string field)
        => await fixture.Redis.HashGetAsync($"rallyhub:verify:{email}", field);

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T14")]
    public async Task A_new_code_replaces_the_old_one()
    {
        var email = NewEmail();
        await IssueAsync(email, "code-a");
        fixture.Time.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal(IssueOutcome.Issued, await IssueAsync(email, "code-b"));

        Assert.Equal("code-b", await FieldAsync(email, "hash"));
        Assert.Equal("0", await FieldAsync(email, "attempts"));
        Assert.Equal("active", await FieldAsync(email, "state"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T15")]
    public async Task Resend_within_60_seconds_is_denied_and_keeps_the_old_code()
    {
        var email = NewEmail();
        await IssueAsync(email, "code-a");

        fixture.Time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(IssueOutcome.Denied, await IssueAsync(email, "code-b"));
        Assert.Equal("code-a", await FieldAsync(email, "hash"));

        fixture.Time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(IssueOutcome.Issued, await IssueAsync(email, "code-b"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T16")]
    public async Task Only_10_codes_are_sent_in_24_hours()
    {
        var email = NewEmail();
        var start = fixture.Time.GetUtcNow();
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(IssueOutcome.Issued, await IssueAsync(email, $"code-{i}"));
            fixture.Time.Advance(TimeSpan.FromSeconds(60));
        }

        fixture.Time.Advance(TimeSpan.FromHours(2));
        Assert.Equal(IssueOutcome.Denied, await IssueAsync(email, "code-11"));
        var ttl = await fixture.Redis.KeyTimeToLiveAsync($"rallyhub:verify:{email}");
        Assert.InRange(ttl!.Value, TimeSpan.FromHours(23), TimeSpan.FromHours(24)); // lần gửi sau không gia hạn quá 24 giờ

        fixture.Time.Advance(start.AddHours(24) - fixture.Time.GetUtcNow());
        Assert.Equal(IssueOutcome.Issued, await IssueAsync(email, "code-next-day"));
        Assert.Equal("1", await FieldAsync(email, "count"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T20")]
    public async Task Twenty_simultaneous_issues_send_one_code()
    {
        var email = NewEmail();

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => IssueAsync(email, $"code-{i}")));

        Assert.Single(outcomes, IssueOutcome.Issued);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T19")]
    public async Task Stopped_redis_throws_the_application_exception()
    {
        var own = new VerificationStoreFixture(); // container riêng vì test tắt Redis
        await own.InitializeAsync();
        try
        {
            await own.Store.EnsureAvailableAsync(default);
            await own.StopRedisAsync();

            await Assert.ThrowsAsync<VerificationStoreUnavailableException>(() => own.Store.EnsureAvailableAsync(default));
            await Assert.ThrowsAsync<VerificationStoreUnavailableException>(() => own.Store.IssueAsync(NewEmail(), "x", default));
        }
        finally
        {
            await own.DisposeAsync();
        }
    }
}
