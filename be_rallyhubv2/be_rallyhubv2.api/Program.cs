
using be_rallyhubv2.application;
using be_rallyhubv2.setup;
using be_rallyhubv2.infrastructure;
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
    .AddApplication()//đăng ký các DI của Application
    .AddInfrastructure(builder.Configuration)//đăng ký DI cho Infrastrcuture
    .AddPersistence(postgres)
    .AddApiFoundation()
    .AddApiSecurity(builder.Configuration);

var app = builder.Build();

app.UseApiPipeline();

app.Run();

public partial class Program;