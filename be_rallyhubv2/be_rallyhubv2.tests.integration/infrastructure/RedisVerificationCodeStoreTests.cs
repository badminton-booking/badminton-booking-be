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

public class RedisVerificationCodeStoreTests(VerificationStoreFixture fixture) : IClassFixture<VerificationStoreFixture>
{
    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private Task<IssueOutcome> IssueAsync(string email, string hash) => fixture.Store.IssueAsync(email, hash, default);

    private Task<CodeAttemptOutcome> AttemptAsync(string email, string hash, bool passwordOk = true)
        => fixture.Store.AttemptAsync(email, hash, passwordOk, default);

    private async Task<string?> FieldAsync(string email, string field)
        => await fixture.Redis.HashGetAsync($"rallyhub:verify:{email}", field);

    private Task<IssueOutcome> IssueResetAsync(string email, string hash)
        => fixture.Store.IssueResetAsync(email, hash, default);

    private Task<CodeAttemptOutcome> AttemptResetAsync(string email, string hash)
        => fixture.Store.AttemptResetAsync(email, hash, default);

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T12")]
    public async Task Reset_checks_hash_before_used_state()
    {
        var email = NewEmail();
        Assert.Equal(IssueOutcome.Issued, await IssueResetAsync(email, "a"));
        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptResetAsync(email, "a"));

        Assert.Equal(CodeAttemptOutcome.Wrong, await AttemptResetAsync(email, "b"));
        Assert.Equal(CodeAttemptOutcome.AlreadyUsed, await AttemptResetAsync(email, "a"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T13")]
    public async Task Reset_has_separate_quota_and_hash_from_verification()
    {
        var email = NewEmail();
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(IssueOutcome.Issued, await IssueAsync(email, "verify"));
            fixture.Time.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.Equal(IssueOutcome.Issued, await IssueResetAsync(email, "reset"));
        Assert.Equal(CodeAttemptOutcome.Wrong, await AttemptResetAsync(email, "verify"));
        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptAsync(email, "verify"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T14")]
    public async Task Reset_quota_restarts_24_hours_after_first_issue()
    {
        var email = NewEmail();
        var start = fixture.Time.GetUtcNow();
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(IssueOutcome.Issued, await IssueResetAsync(email, "a"));
            fixture.Time.Advance(TimeSpan.FromSeconds(60));
        }

        Assert.Equal(IssueOutcome.Denied, await IssueResetAsync(email, "b"));
        fixture.Time.Advance(start.AddHours(24) - fixture.Time.GetUtcNow());
        Assert.Equal(IssueOutcome.Issued, await IssueResetAsync(email, "c"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T15")]
    public async Task New_reset_code_replaces_old_hash_and_clears_wrong_attempts()
    {
        var email = NewEmail();
        Assert.Equal(IssueOutcome.Issued, await IssueResetAsync(email, "a"));
        for (var i = 0; i < 4; i++)
            Assert.Equal(CodeAttemptOutcome.Wrong, await AttemptResetAsync(email, "wrong"));

        fixture.Time.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(IssueOutcome.Issued, await IssueResetAsync(email, "b"));
        Assert.Equal(CodeAttemptOutcome.Wrong, await AttemptResetAsync(email, "a"));
        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptResetAsync(email, "b"));
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T13")]
    [InlineData(14, "code-a", CodeAttemptOutcome.Verified)]
    [InlineData(15, "code-a", CodeAttemptOutcome.Verified)]
    [InlineData(16, "code-a", CodeAttemptOutcome.Expired)]
    [InlineData(16, "wrong", CodeAttemptOutcome.Wrong)]
    public async Task A_code_lives_for_15_minutes(int minutes, string hash, CodeAttemptOutcome expected)
    {
        var email = NewEmail();
        await IssueAsync(email, "code-a");
        fixture.Time.Advance(TimeSpan.FromMinutes(minutes));

        Assert.Equal(expected, await AttemptAsync(email, hash));
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T17")]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Five_wrong_attempts_cancel_the_code(int wrongPasswords)
    {
        var email = NewEmail();
        await IssueAsync(email, "code-a");
        for (var i = 0; i < 5; i++)
        {
            var passwordOk = i >= wrongPasswords;
            var hash = passwordOk ? "wrong" : "code-a";
            Assert.Equal(CodeAttemptOutcome.Wrong, await AttemptAsync(email, hash, passwordOk));
        }

        Assert.Equal(CodeAttemptOutcome.Expired, await AttemptAsync(email, "code-a"));

        fixture.Time.Advance(TimeSpan.FromSeconds(60));
        await IssueAsync(email, "code-b");
        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptAsync(email, "code-b"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T17")]
    public async Task Four_wrong_attempts_do_not_cancel_the_code()
    {
        var email = NewEmail();
        await IssueAsync(email, "code-a");
        for (var i = 0; i < 4; i++) await AttemptAsync(email, "wrong");

        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptAsync(email, "code-a"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T18")]
    public async Task Missing_and_used_codes_are_reported()
    {
        var email = NewEmail();
        Assert.Equal(CodeAttemptOutcome.NoCode, await AttemptAsync(email, "code-a"));

        await IssueAsync(email, "code-a");
        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptAsync(email, "code-a"));

        Assert.Equal(CodeAttemptOutcome.AlreadyUsed, await AttemptAsync(email, "code-a"));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T20")]
    public async Task Twenty_simultaneous_attempts_verify_once()
    {
        var email = NewEmail();
        await IssueAsync(email, "code-a");

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => AttemptAsync(email, "code-a")));

        Assert.Single(outcomes, CodeAttemptOutcome.Verified);
        Assert.Equal(19, outcomes.Count(outcome => outcome == CodeAttemptOutcome.AlreadyUsed));
    }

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
        Assert.Equal(CodeAttemptOutcome.Wrong, await AttemptAsync(email, "code-a"));
        Assert.Equal(CodeAttemptOutcome.Verified, await AttemptAsync(email, "code-b"));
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

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T36")]
    [InlineData("verify")]
    [InlineData("reset")]
    public async Task A_code_issued_near_the_end_of_the_window_keeps_its_15_minutes(string kind)
    {
        var email = NewEmail();
        var key = $"rallyhub:{kind}:{email}";
        Task<IssueOutcome> Issue(string hash) => kind == "reset" ? IssueResetAsync(email, hash) : IssueAsync(email, hash);

        await Issue("code-a");
        // Đồng hồ giả không đổi giờ của Redis, nên đặt thẳng TTL còn 10 phút
        await fixture.Redis.KeyExpireAsync(key, TimeSpan.FromMinutes(10));
        fixture.Time.Advance(TimeSpan.FromSeconds(60));

        Assert.Equal(IssueOutcome.Issued, await Issue("code-b"));

        var ttl = await fixture.Redis.KeyTimeToLiveAsync(key);
        Assert.InRange(ttl!.Value, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
        Assert.Equal("2", (string?)await fixture.Redis.HashGetAsync(key, "count")); // vẫn đếm tiếp trong cửa sổ 24 giờ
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
            await Assert.ThrowsAsync<VerificationStoreUnavailableException>(() => own.Store.AttemptAsync(NewEmail(), "x", true, default));
        }
        finally
        {
            await own.DisposeAsync();
        }
    }
}
