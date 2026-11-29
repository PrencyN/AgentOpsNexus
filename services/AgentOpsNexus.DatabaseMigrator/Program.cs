using AgentOpsNexus.AgentApi.Data;
using Microsoft.EntityFrameworkCore;

const string connectionStringVariable =
    "ConnectionStrings__AgentOpsDatabase";

var connectionString =
    Environment.GetEnvironmentVariable(
        connectionStringVariable);

if (string.IsNullOrWhiteSpace(
        connectionString))
{
    Console.Error.WriteLine(
        $"Required environment variable " +
        $"'{connectionStringVariable}' is missing.");

    return 1;
}

Console.WriteLine(
    "Starting AgentOps Nexus database migration.");

var optionsBuilder =
    new DbContextOptionsBuilder<
        AgentOpsDbContext>();

optionsBuilder.UseSqlServer(
    connectionString,
    sqlServerOptions =>
    {
        sqlServerOptions.MigrationsAssembly(
            "AgentOpsNexus.AgentApi." +
            "SqlServerMigrations");

        sqlServerOptions.EnableRetryOnFailure(
            maxRetryCount:
                5,
            maxRetryDelay:
                TimeSpan.FromSeconds(30),
            errorNumbersToAdd:
                null);
    });

try
{
    await using var dbContext =
        new AgentOpsDbContext(
            optionsBuilder.Options);

    var pendingMigrations =
        (
            await dbContext.Database
                .GetPendingMigrationsAsync()
        )
        .ToArray();

    if (pendingMigrations.Length == 0)
    {
        Console.WriteLine(
            "Database is already up to date.");

        return 0;
    }

    Console.WriteLine(
        $"Applying {pendingMigrations.Length} " +
        "pending migration(s).");

    foreach (var migration in pendingMigrations)
    {
        Console.WriteLine(
            $"Pending migration: {migration}");
    }

    await dbContext.Database
        .MigrateAsync();

    var remainingMigrations =
        (
            await dbContext.Database
                .GetPendingMigrationsAsync()
        )
        .ToArray();

    if (remainingMigrations.Length != 0)
    {
        Console.Error.WriteLine(
            "Database migration completed, " +
            "but pending migrations remain.");

        return 2;
    }

    Console.WriteLine(
        "AgentOps Nexus database migration " +
        "completed successfully.");

    return 0;
}
catch (Exception exception)
{
    /*
     * Do not print the connection string.
     * Exception details may contain provider/server
     * information, so keep production failure output
     * intentionally concise.
     */
    Console.Error.WriteLine(
        "AgentOps Nexus database migration failed.");

    Console.Error.WriteLine(
        $"{exception.GetType().Name}: " +
        $"{exception.Message}");

    return 3;
}
