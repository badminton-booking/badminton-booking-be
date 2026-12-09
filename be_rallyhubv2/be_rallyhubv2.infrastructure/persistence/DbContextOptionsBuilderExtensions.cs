using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence;

public static class DbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder UseAppPostgres(this DbContextOptionsBuilder optionsBuilder, string connectionString)
        => optionsBuilder
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
}