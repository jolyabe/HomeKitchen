using System.Data.Common;
using HomeKitchen.Api.Persistence.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;

namespace HomeKitchen.Api.Persistence;

internal static class KitchenDatabase
{
    internal static async Task Initialize(KitchenDb db)
    {
        if (await db.GetService<IRelationalDatabaseCreator>().ExistsAsync())
            await AdoptLegacySchema(db);

        await db.Database.MigrateAsync();
        await KitchenSeed.PopulateEmptyDatabase(db);
    }

    private static async Task AdoptLegacySchema(KitchenDb db)
    {
        var connection = db.Database.GetDbConnection();
        // SQLite holds a writer lock across inspection and history registration.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var sqliteTransaction = transaction.GetDbTransaction();
        var history = db.GetService<IHistoryRepository>();
        var initialMigration = db.GetService<IMigrationsAssembly>().FindMigrationId(nameof(InitialKitchen))
            ?? throw new InvalidOperationException("The initial kitchen migration is missing.");
        var applied = await history.GetAppliedMigrationsAsync();
        if (applied.Any(x => x.MigrationId == initialMigration))
            return;

        var existingSchema = await ReadSchema(connection, sqliteTransaction);
        if (applied.Count == 0 && existingSchema.Count == 0)
            return;

        if (applied.Count != 0 || !existingSchema.SequenceEqual(await ReadInitialSchema(db, initialMigration)) ||
            await HasBrokenForeignKeys(connection, sqliteTransaction))
        {
            throw new InvalidOperationException(
                $"The legacy kitchen schema at '{connection.DataSource}' is incompatible with the initial migration.");
        }

        await db.Database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript());
        await db.Database.ExecuteSqlRawAsync(history.GetInsertScript(new HistoryRow(initialMigration, ProductInfo.GetVersion())));
        await transaction.CommitAsync();
    }

    private static async Task<List<SchemaObject>> ReadInitialSchema(KitchenDb db, string initialMigration)
    {
        // Compare against a copy of the initial migration even after the current model changes.
        await using var reference = new SqliteConnection("Data Source=:memory:;Pooling=False");
        await reference.OpenAsync();
        await using var create = reference.CreateCommand();
        create.CommandText = db.GetService<IMigrator>().GenerateScript(
            toMigration: initialMigration, options: MigrationsSqlGenerationOptions.NoTransactions);
        await create.ExecuteNonQueryAsync();
        return await ReadSchema(reference);
    }

    private static async Task<List<SchemaObject>> ReadSchema(DbConnection connection, DbTransaction? transaction = null)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT type, name, sql
            FROM sqlite_schema
            WHERE substr(name, 1, 7) <> 'sqlite_' AND name NOT IN ('__EFMigrationsHistory', '__EFMigrationsLock')
            ORDER BY type, name
            """;
        await using var reader = await command.ExecuteReaderAsync();
        var schema = new List<SchemaObject>();
        while (await reader.ReadAsync())
            schema.Add(new SchemaObject(reader.GetString(0), reader.GetString(1), reader.GetString(2).ReplaceLineEndings("\n")));
        return schema;
    }

    private static async Task<bool> HasBrokenForeignKeys(DbConnection connection, DbTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA foreign_key_check";
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync();
    }

    private sealed record SchemaObject(string Type, string Name, string Sql);
}
