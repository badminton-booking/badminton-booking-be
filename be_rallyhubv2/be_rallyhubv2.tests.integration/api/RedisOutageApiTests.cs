using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.services;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

public sealed class RedisOutageApiFactory : AuthApiFactory
{
    public Task StopRedisAsync() => Redis.StopAsync();
    public Task PauseRedisAsync() => Redis.PauseAsync();
    public Task StopPostgresAsync() => Postgres.StopAsync();
}

// Redis trỏ tới cổng không có gì, giống app khởi động lúc Redis đang chết
public sealed class NoRedisApiFactory : AuthApiFactory
{
    protected override Dictionary<string, string> Settings()
    {
        var settings = base.Settings();
        settings["ConnectionStrings:Redis"] = "127.0.0.1:1";
        return settings;
    }
}

public class RedisOutageApiTests
{
    private const string Url = "/api/v1/platform-configs";

    // Mỗi test một factory mới (có Postgres và Redis riêng), vì test làm hỏng hạ tầng
    private static async Task RunAsync<TFactory>(Func<TFactory, Task> test) where TFactory : ApiFactory, new()
    {
        var factory = new TFactory();
        await factory.InitializeAsync();
        try { await test(factory); }
        finally { await ((IAsyncLifetime)factory).DisposeAsync(); }
    }

    private static async Task<HttpClient> SignedInAsync(ApiFactory factory, string email, string password)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        (await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password })).EnsureSuccessStatusCode();
        return client;
    }

    private static Task<HttpClient> AdminAsync(ApiFactory factory)
        => SignedInAsync(factory, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

    private static async Task<(HttpResponseMessage Response, TimeSpan Took)> TimedGetAsync(HttpClient client, string url)
    {
        var watch = Stopwatch.StartNew();
        var response = await client.GetAsync(url);
        return (response, watch.Elapsed);
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T21"), Trait("Spec", "TDD-PLATFORM-001/T26")]
    public Task Stopped_redis_still_serves_configs_checks_permissions_and_reports_degraded()
        => RunAsync<RedisOutageApiFactory>(async factory =>
        {
            var admin = await AdminAsync(factory);
            var email = $"{Guid.NewGuid():N}@example.com";
            await factory.AddUserAsync(email, "Password-123456", UserStatus.Verified);
            var customer = await SignedInAsync(factory, email, "Password-123456");
            (await admin.GetAsync(Url)).EnsureSuccessStatusCode();   // làm nóng: tạo kết nối Redis khi Redis còn sống

            await factory.StopRedisAsync();

            // T21: admin vẫn xem được, đủ 6 cấu hình, nhanh
            var (configs, took) = await TimedGetAsync(admin, Url);
            Assert.Equal(HttpStatusCode.OK, configs.StatusCode);
            Assert.Equal(6, (await configs.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt32());
            Assert.True(took <= TimeSpan.FromSeconds(2.5), $"took {took}");

            var ready = await factory.CreateClient().GetAsync("/health/ready");
            Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
            Assert.Equal("Degraded", await ready.Content.ReadAsStringAsync());

            // T26: đọc thẳng DB không cấp nhầm quyền
            var forbidden = await customer.GetAsync(Url);
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            Assert.Equal("Auth.Forbidden", (await forbidden.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        });

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T22")]
    public Task Hung_redis_slows_only_the_first_requests()
        => RunAsync<RedisOutageApiFactory>(async factory =>
        {
            var admin = await AdminAsync(factory);
            (await admin.GetAsync(Url)).EnsureSuccessStatusCode();   // làm nóng: tạo kết nối Redis khi Redis còn sống
            await factory.PauseRedisAsync();
            // Ngưỡng 2, mỗi lần hỏi chờ tối đa 0,5 s: request 1 hỏi 2 lần (Get, Set) rồi ngắt, các request sau không chạm Redis
            double[] limitsSeconds = [1.5, 0.5, 0.5, 0.5];

            for (var i = 0; i < limitsSeconds.Length; i++) //0.5s chõ mỗi, get và set 2 lần 1s < 1.5s trừ hao, các lần sau đọc thằng db là 0s
            {
                var (response, took) = await TimedGetAsync(admin, Url);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.True(took <= TimeSpan.FromSeconds(limitsSeconds[i]), $"request {i + 1}: {took}");
            }

            Assert.Equal(CircuitState.Open, factory.Services.GetRequiredService<RedisGuard>().State);
        });

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T23")]
    public Task App_starts_and_serves_when_redis_is_down_from_the_start()
        => RunAsync<NoRedisApiFactory>(async factory =>
        {
            var admin = await AdminAsync(factory);

            var (response, took) = await TimedGetAsync(admin, Url);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            //connect retry cho StackExchange.Redis quản, tự động retry connect Redis
            //ở bước Connect với Multiplexer chỉ lần đầu tiên
            Assert.True(took <= TimeSpan.FromSeconds(3.5), $"took {took}");
        });

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T24")]
    public Task Database_down_still_makes_ready_unhealthy()
        => RunAsync<RedisOutageApiFactory>(async factory =>
        {
            _ = factory.CreateClient();   // khởi động app (seed DB) trước khi tắt Postgres
            await factory.StopPostgresAsync();

            var ready = await factory.CreateClient().GetAsync("/health/ready");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
            Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());
        });
}