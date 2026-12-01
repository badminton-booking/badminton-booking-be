
using be_rallyhubv2.application.dependencyInjection;
using be_rallyhubv2.dependencyInjection.extensions;
using be_rallyhubv2.dependencyInjection.openapi;
using be_rallyhubv2.infrastructure.dependencyInjection;
using be_rallyhubv2.persistence.dependencyInjection;
using be_rallyhubv2.startup;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {SourceContext}: {Message:lj}{NewLine}{Exception}"));

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 10 * 1024 * 1024);

var postgres = builder.Configuration.GetConnectionString("Postgres")
               ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:Postgres");

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddPersistence(postgres)
    .AddApiFoundation()
    .AddApiSecurity(builder.Configuration);

var app = builder.Build();

app.UseApiPipeline();

app.Run();

public partial class Program;