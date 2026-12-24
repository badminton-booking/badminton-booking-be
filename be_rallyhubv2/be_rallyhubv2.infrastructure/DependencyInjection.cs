using System.Reflection;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.persistence;
using be_rallyhubv2.infrastructure.persistence.repositories;
using be_rallyhubv2.infrastructure.persistence.seeding;
using be_rallyhubv2.infrastructure.services;
using Google.Apis.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace be_rallyhubv2.infrastructure;

public static class DependencyInjection
{
    // Dịch vụ bên ngoài: JWT, mật khẩu, mail, Cloudinary, Redis, Google
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<JwtOptions>(JwtOptions.SectionName);
        services.AddValidatedOptions<PasswordHashingOptions>(PasswordHashingOptions.SectionName);
        services.AddValidatedOptions<MailOptions>(MailOptions.SectionName);
        services.AddValidatedOptions<CloudinaryOptions>(CloudinaryOptions.SectionName);

        var redisConnectionString = configuration.GetConnectionString("Redis")
                                    ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings.Redis");


        services.AddRedis(redisConnectionString);
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IFileStorage, CloudinaryFileStorage>();
        services.AddOptions<GoogleOptions>().BindConfiguration(GoogleOptions.SectionName);
        services.AddSingleton<IGoogleTokenVerifier, GoogleTokenVerifier>();

        return services;
    }

    // Database: DbContext, UnitOfWork, repository, seeding.
    // Tách riêng khỏi AddInfrastructure vì test dựng từng phần độc lập (PostgreSqlFixture, StartupValidationTests).
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
        });

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddRepositoriesFromAssembly(typeof(AppDbContext).Assembly);

        services.AddScoped<ReferenceDataSeeder>();
        services.AddHostedService<DatabaseInitializationService>();

        return services;
    }

    // Đăng ký mọi class tên XxxRepository với interface IXxxRepository của nó
    public static IServiceCollection AddRepositoriesFromAssembly(this IServiceCollection services, Assembly assembly)
    {
        var implementations = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
                           && type.Name.EndsWith("Repository"));

        foreach (var implementation in implementations)
        {
            var contract = implementation.GetInterfaces()
                .FirstOrDefault(@interface => @interface.Name == "I" + implementation.Name);

            if (contract is not null)
                services.AddScoped(contract, implementation);
        }

        return services;
    }

    private static void AddValidatedOptions<TOptions>(this IServiceCollection services, string sectionName)
        where TOptions : class
        => services.AddOptions<TOptions>()
            .BindConfiguration(sectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

    //Redis: một multiplexer dùng chung + bộ ngắt
    public static IServiceCollection AddRedis(this IServiceCollection services, string connectionString)
    {
        services.AddLogging();
        services.AddValidatedOptions<RedisOptions>(RedisOptions.SectionName);
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<IConnectionMultiplexer>(x =>
        {
            var o = x.GetRequiredService<IOptions<RedisOptions>>().Value;
            var config = ConfigurationOptions.Parse(connectionString);
            config.AbortOnConnectFail = false;
            config.BacklogPolicy = BacklogPolicy.FailFast;
            config.ConnectTimeout = o.ConnectTimeoutMs;
            config.AsyncTimeout = o.OperationTimeoutMs;
            config.SyncTimeout = o.OperationTimeoutMs;

            var log = x.GetRequiredService<ILogger<RedisGuard>>();
            var mux = ConnectionMultiplexer.Connect(config);
            mux.ConnectionFailed += (_, e) =>//khi mất kết nối thì chạy hàm này 
                log.LogWarning(e.Exception, "Redis connection failed: {FailureType} {Endpoint}", e.FailureType,
                    e.EndPoint);
            mux.ConnectionRestored += (_, e) =>//khi kết nói được thì chạy hàm này 
                log.LogWarning("Redis connection restored: {Endpoint}", e.EndPoint);
            return mux;
        });

        services.AddStackExchangeRedisCache(options => options.InstanceName = "rallyhub:");
        services.AddOptions<RedisCacheOptions>()
            .Configure<IServiceProvider>((options, x) =>
                options.ConnectionMultiplexerFactory =
                    () => Task.FromResult(x.GetRequiredService<IConnectionMultiplexer>()));

        services.AddSingleton<RedisGuard>();
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddSingleton<IVerificationCodeStore, RedisVerificationCodeStore>();
        return services;
    }
}
