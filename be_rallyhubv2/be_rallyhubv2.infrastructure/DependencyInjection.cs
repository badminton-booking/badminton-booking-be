using System.Reflection;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.persistence;
using be_rallyhubv2.infrastructure.persistence.repositories;
using be_rallyhubv2.infrastructure.persistence.seeding;
using be_rallyhubv2.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
            options.InstanceName = "rallyhub:";
        });

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IFileStorage, CloudinaryFileStorage>();
        services.AddSingleton<ICacheService, RedisCacheService>();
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
}
