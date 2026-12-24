using be_rallyhubv2.application.common;
using be_rallyhubv2.infrastructure.services;
using be_rallyhubv2.infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.unit.infrastructure;

public class InfrastructureRegistrationTests
{
    private static Dictionary<string, string?> ValidSettings() => new()
    {
        ["Jwt:Issuer"] = "rallyhub",
        ["Jwt:Audience"] = "rallyhub-clients",
        ["Jwt:SigningKey"] = "0123456789-0123456789-0123456789-ab",
        ["PasswordHashing:Pepper"] = "pepper-pepper-pepper",
        ["Mail:Host"] = "localhost",
        ["Mail:FromAddress"] = "no-reply@rallyhub.test",
        ["Mail:DisplayName"] = "RallyHub",
        ["Cloudinary:CloudName"] = "demo",
        ["Cloudinary:ApiKey"] = "key",
        ["Cloudinary:ApiSecret"] = "secret",
        ["ConnectionStrings:Redis"] = "localhost:6379"
    };

    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void All_infrastructure_services_can_be_resolved()
    {
        using var provider = Build(ValidSettings());

        Assert.NotNull(provider.GetRequiredService<ITokenService>());
        Assert.NotNull(provider.GetRequiredService<IPasswordHasher>());
        Assert.NotNull(provider.GetRequiredService<IEmailSender>());
        Assert.NotNull(provider.GetRequiredService<IFileStorage>());
        Assert.NotNull(provider.GetRequiredService<ICacheService>());
        Assert.NotNull(provider.GetRequiredService<RedisGuard>());
    }

    [Fact]
    public void Short_signing_key_fails_options_validation()
    {
        var settings = ValidSettings();
        settings["Jwt:SigningKey"] = "too-short";
        using var provider = Build(settings);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<JwtOptions>>().Value);
    }

    [Fact]
    public void Missing_redis_connection_string_throws_at_registration()
    {
        var settings = ValidSettings();
        settings.Remove("ConnectionStrings:Redis");

        Assert.Throws<InvalidOperationException>(() => Build(settings));
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T15")]
    public void Resolving_the_cache_does_not_connect_to_redis()
    {
        var settings = ValidSettings();
        settings["ConnectionStrings:Redis"] = "localhost:1";   // cổng không có Redis
        using var provider = Build(settings);
        var watch = System.Diagnostics.Stopwatch.StartNew();

        Assert.NotNull(provider.GetRequiredService<ICacheService>());
        Assert.NotNull(provider.GetRequiredService<RedisGuard>());
        //Test: redis chưa kết nối, chỉ mới tạo DI dựng object
        Assert.True(watch.Elapsed < TimeSpan.FromMilliseconds(500), $"took {watch.Elapsed}");
    }

    [Theory, Trait("Spec", "TDD-PLATFORM-001/T16")]
    [InlineData("Redis:FailureThreshold", "0")]
    [InlineData("Redis:BreakSeconds", "601")]
    public void Out_of_range_redis_options_fail_validation(string key, string value)
    {
        var settings = ValidSettings();
        settings[key] = value;
        using var provider = Build(settings);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<RedisOptions>>().Value);
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T16")]
    public void Redis_options_have_defaults()
    {
        using var provider = Build(ValidSettings());

        var o = provider.GetRequiredService<IOptions<RedisOptions>>().Value;
        Assert.Equal((2, 30, 500, 1000), (o.FailureThreshold, o.BreakSeconds, o.OperationTimeoutMs, o.ConnectTimeoutMs));
    }
}