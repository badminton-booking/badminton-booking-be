using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace be_rallyhubv2.application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection service)
    {
        service.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        service.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);

            config.AddOpenBehavior(typeof(LoggingBehavior<,>));
            config.AddOpenBehavior(typeof(ValidationBehavior<,>));
            config.AddOpenBehavior(typeof(CachingBehavior<,>));
            config.AddOpenBehavior(typeof(ConstraintViolationBehavior<,>));
            config.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });

        service.TryAddSingleton(TimeProvider.System);
        service.AddScoped<IPostCommitActionQueue, PostCommitActionQueue>();
        service.AddScoped<IPermissionService, PermissionService>();
        service.AddScoped<SessionIssuer>();
        service.AddScoped<VerificationCodeSender>();
        return service;
    }
}