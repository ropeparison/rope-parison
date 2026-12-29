using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RopeParison.Data;

if (args.Length is 2 or 3 && args[0] == "script")
{
    // Script generation does not connect to SQL or load application settings.
    using var context = new DataContext(new DbContextOptionsBuilder<DataContext>()
        .UseSqlServer("Server=localhost;Database=OfflineScriptOnly;Integrated Security=True").Options);
    var migrations = context.Database.GetMigrations().ToArray();
    if (args[1] != "0" && !migrations.Contains(args[1]))
        throw new ArgumentException("Baseline must be an exact committed migration ID or 0.");
    if (args.Length == 3 && !migrations.Contains(args[2]))
        throw new ArgumentException("Target must be an exact committed migration ID.");
    var target = args.Length == 3 ? args[2] : migrations.Last();
    if (args[1] != "0" && Array.IndexOf(migrations, args[1]) > Array.IndexOf(migrations, target))
        throw new ArgumentException("This tool only generates forward migrations.");
    // Computed-column indexes require these session options, including under sqlcmd.
    Console.WriteLine("SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET QUOTED_IDENTIFIER ON; SET NUMERIC_ROUNDABORT OFF;\nGO");
    Console.Write(context.GetService<IMigrator>().GenerateScript(args[1], target,
        MigrationsSqlGenerationOptions.Idempotent));
    return;
}
if (args.Length == 2 && args[0] == "inspect-production" && args[1] == "RopeParisonData")
{
    var token = Environment.GetEnvironmentVariable("ROPEPARISON_RELEASE_SQL_TOKEN")
        ?? throw new InvalidOperationException("An explicit SQL access token is required.");
    await using var connection = new SqlConnection(
        "Server=tcp:ropeparison.database.windows.net,1433;Database=RopeParisonData;Encrypt=True;TrustServerCertificate=False;ApplicationIntent=ReadOnly;Connect Timeout=15")
        { AccessToken = token };
    try
    {
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        // Fixed reviewed SELECT-only SQL, not caller-supplied executable SQL.
        command.CommandText = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Preflight.sql"));
        command.CommandTimeout = 30;
        await using var reader = await command.ExecuteReaderAsync();
        do
        {
            Console.WriteLine(string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)));
            while (await reader.ReadAsync())
                Console.WriteLine(string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i).ToString())));
        } while (await reader.NextResultAsync());
    }
    catch (SqlException error)
    {
        Console.Error.WriteLine($"Production read failed (SQL error {error.Number}); no access or firewall changes attempted.");
        Environment.ExitCode = 1;
    }
    return;
}
throw new ArgumentException("Use script <baseline-migration-id> [target-migration-id] or inspect-production RopeParisonData.");
