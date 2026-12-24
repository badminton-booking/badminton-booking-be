using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using be_rallyhubv2.application.common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

// Thay SMTP thật: giữ lại email để test đọc được mã
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public bool Fail { get; set; }
    public int Count => _sent.Count;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Fail) throw new InvalidOperationException("SMTP down");

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> To(string email) => _sent.Where(message => message.To == email).ToList();

    public static string CodeIn(EmailMessage message) => Regex.Match(message.HtmlBody, @"(?<![#\d])\d{6}(?!\d)").Value;
}

public sealed class AdvanceableTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan amount) => _now += amount;
}

public class RegisterApiFactory : AuthApiFactory
{
    public CapturingEmailSender Emails { get; } = new();

    public Task PauseRedisAsync() => Redis.PauseAsync();
    public Task UnpauseRedisAsync() => Redis.UnpauseAsync();

    protected override Dictionary<string, string> Settings()
    {
        var settings = base.Settings();
        settings["Redis:BreakSeconds"] = "2";
        return settings;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }
}

public sealed class RateLimitedRegisterApiFactory : RegisterApiFactory
{
    protected override Dictionary<string, string> Settings()
    {
        var settings = base.Settings();
        settings["RateLimiting:AuthPerMinute"] = "3";
        return settings;
    }
}
