using be_rallyhubv2.application.common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace be_rallyhubv2.infrastructure.persistence.seeding;

public sealed class DatabaseInitializationService(IServiceProvider services, IHostEnvironment environment): IHostedService
{
    
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        if (environment.IsDevelopment())
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        
        await scope.ServiceProvider.GetRequiredService<ReferenceDataSeeder>().SeedAsync(cancellationToken);
        
        var configuration = scope.ServiceProvider.GetService<IConfiguration>();
        var passwordHasher = scope.ServiceProvider.GetService<IPasswordHasher>();

        if (configuration is not null && passwordHasher is not null)
        {
            await BootstrapAdminSeeder.EnsureAsync(
                db,
                passwordHasher,
                configuration["BootstrapAdmin:Email"],
                configuration["BootstrapAdmin:Password"],
                cancellationToken);
        }
        
    }

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;
}