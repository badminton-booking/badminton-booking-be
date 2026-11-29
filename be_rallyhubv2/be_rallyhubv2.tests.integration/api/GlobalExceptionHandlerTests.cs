using System.Globalization;
using System.Text.Json;
using be_rallyhubv2.domain.exceptions;
using be_rallyhubv2.middlewares;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace be_rallyhubv2.tests.integration.api;

public class GlobalExceptionHandlerTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static async Task<(int Status, JsonElement Body)> HandleAsync(Exception exception, string environment = "Production")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        services.AddOptions();

        var context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        context.Response.Body = new MemoryStream();
        CultureInfo.CurrentUICulture = new CultureInfo("en");

        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance, new Env(environment));
        await handler.TryHandleAsync(context, exception, default);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);

        return (context.Response.StatusCode, document.RootElement.Clone());
    }

    [Fact]
    public async Task Validation_exception_becomes_422_with_field_errors()
    {
        var exception = new ValidationException(new[]
        {
            new ValidationFailure("Email", "Email is bad.") { ErrorCode = "Unknown.Code" }
        });

        var (status, body) = await HandleAsync(exception);

        Assert.Equal(422, status);
        Assert.Equal("Validation.Failed", body.GetProperty("code").GetString());
        var error = body.GetProperty("errors")[0];
        Assert.Equal("email", error.GetProperty("field").GetString());
        Assert.Equal("Email is bad.", error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Concurrency_conflict_becomes_409()
    {
        var (status, body) = await HandleAsync(new ConcurrencyConflictException());

        Assert.Equal(409, status);
        Assert.Equal("Common.ConcurrencyConflict", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Unexpected_exception_hides_details_outside_development()
    {
        var (status, body) = await HandleAsync(new InvalidOperationException("secret internal detail"));

        Assert.Equal(500, status);
        Assert.Equal("Common.Unexpected", body.GetProperty("code").GetString());
        Assert.DoesNotContain("secret internal detail", body.GetRawText());
    }

    [Fact]
    public async Task Unexpected_exception_shows_details_in_development()
    {
        var (_, body) = await HandleAsync(new InvalidOperationException("secret internal detail"), "Development");

        Assert.Contains("secret internal detail", body.GetRawText());
    }
}