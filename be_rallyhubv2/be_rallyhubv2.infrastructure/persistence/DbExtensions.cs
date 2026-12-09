using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence;

public static class DbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder UseAppPostgres(this DbContextOptionsBuilder optionsBuilder, string connectionString)
        => optionsBuilder
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention();
}

public static class DbFilters
{
    public const string NotDeleted = "is_deleted = false";
}
