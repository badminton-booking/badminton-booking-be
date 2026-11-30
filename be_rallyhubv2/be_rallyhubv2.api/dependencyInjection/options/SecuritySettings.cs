namespace be_rallyhubv2.dependencyInjection.options;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";
    
    public string[] AllowedOrigins { get; init; } = [];
}

public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimiting";

    public int GlobalPerMinute { get; init; } = 100;
    public int AuthPerMinute { get; init; } = 5;
    public int WebhookPerMinute { get; init; } = 300;
}