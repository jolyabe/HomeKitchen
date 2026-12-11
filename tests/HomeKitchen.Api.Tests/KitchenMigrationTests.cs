using System.Net.Http.Json;
using HomeKitchen.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace HomeKitchen.Api.Tests;

public sealed class KitchenMigrationTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("home-kitchen-migration-").FullName;
    private string DatabasePath => Path.Combine(directory, "test.db");

    [Fact]
    public async Task Fresh_database_runs_the_initial_migration_and_seeds_the_catalog()
    {
        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        Assert.Contains(await http.GetFromJsonAsync<RecipeDto[]>("/api/recipes") ?? [], x => x.Id == "toast");
        Assert.EndsWith("_InitialKitchen", ReadMigrationId());
    }

    [Fact]
    public async Task Upgrade_keeps_populated_legacy_data_and_can_restart()
    {
        ExecuteSql(LegacySchema + """

            INSERT INTO "Foods" VALUES ('home-pear', 'Груша', 'Фрукты', 'груша');
            INSERT INTO "Photos" VALUES ('my-photo', 'image/png', X'89504E470D0A1A0A');
            INSERT INTO "Recipes" VALUES ('home-dish', 'Семейный рецепт', 27, 4, 100, '/api/photos/my-photo',
                'Обжарьте грушу.', 1, '[{"FoodId":"home-pear","Name":"Груша","Amount":"2 шт."}]',
                '[{"Title":"Обжарьте","Instruction":"Обжарьте грушу."}]');
            INSERT INTO "Pantry" VALUES ('home-pear');
            INSERT INTO "Menu" VALUES ('2026-01-05', 'dinner', 'home-dish');
            INSERT INTO "Shopping" VALUES ('home-pear', '5 шт.', 1);
            INSERT INTO "Saved" VALUES ('home-dish');
            """);

        using (var factory = CreateFactory())
        using (var http = factory.CreateClient())
        {
            var recipe = Assert.Single(await http.GetFromJsonAsync<RecipeDto[]>("/api/book/quick-dinners") ?? []);
            Assert.Equal("Семейный рецепт", recipe.Title);
            Assert.True(recipe.IsOwn);
            Assert.True(recipe.IsSaved);
            Assert.True(Assert.Single(recipe.Ingredients).AtHome);
            Assert.Equal("Обжарьте грушу.", Assert.Single(recipe.Steps).Instruction);
            Assert.Equal(Convert.FromHexString("89504E470D0A1A0A"), await http.GetByteArrayAsync(recipe.Image));

            var item = Assert.Single(await http.GetFromJsonAsync<ShoppingDto[]>("/api/shopping") ?? []);
            Assert.Equal(new ShoppingDto("home-pear", "Груша", "5 шт.", true), item);
            var menu = Assert.Single(await http.GetFromJsonAsync<MenuDto[]>("/api/menu?from=2026-01-05") ?? []);
            Assert.Equal("home-dish", menu.RecipeId);
            Assert.EndsWith("_InitialKitchen", ReadMigrationId());
        }

        using var reopened = CreateFactory();
        using var restartedHttp = reopened.CreateClient();
        var catalog = await restartedHttp.GetFromJsonAsync<RecipeDto[]>("/api/recipes");
        Assert.Equal("home-dish", Assert.Single(catalog ?? []).Id);
        Assert.Equal(1L, ReadScalar("SELECT COUNT(*) FROM __EFMigrationsHistory"));
    }

    [Fact]
    public async Task A_legacy_file_with_only_a_pantry_is_adopted_without_demo_data()
    {
        ExecuteSql(LegacySchema + """

            INSERT INTO "Foods" VALUES ('home-pear', 'Груша', 'Фрукты', 'груша');
            INSERT INTO "Pantry" VALUES ('home-pear');
            """);

        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        Assert.Empty(await http.GetFromJsonAsync<RecipeDto[]>("/api/recipes") ?? []);
        var food = Assert.Single(await http.GetFromJsonAsync<FoodDto[]>("/api/ingredients") ?? []);
        Assert.Equal(new FoodDto("home-pear", "Груша", "Фрукты", true), food);
    }

    [Fact]
    public void Upgrade_refuses_a_legacy_database_with_a_missing_unique_index()
    {
        ExecuteSql(LegacySchema + """

            DROP INDEX "IX_Foods_Key";
            INSERT INTO "Foods" VALUES ('home-pear', 'Груша', 'Фрукты', 'груша');
            """);

        using var factory = CreateFactory();
        var failure = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("legacy kitchen schema", failure.Message);
        Assert.Equal("Груша", ReadScalar("SELECT Name FROM Foods WHERE Id = 'home-pear'"));
        Assert.Equal(0L, ReadScalar("SELECT COUNT(*) FROM sqlite_schema WHERE name = '__EFMigrationsHistory'"));
    }

    private WebApplicationFactory<Program> CreateFactory() => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder => builder.UseSetting("Kitchen:DatabasePath", DatabasePath));

    private string ReadMigrationId() => Assert.IsType<string>(ReadScalar("""
        SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId LIMIT 1
        """));

    private object? ReadScalar(string sql)
    {
        using var connection = OpenDatabase();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private void ExecuteSql(string sql)
    {
        using var connection = OpenDatabase();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private SqliteConnection OpenDatabase()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            ForeignKeys = true,
            Pooling = false,
        }.ToString());
        connection.Open();
        return connection;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }

    // Schema captured from the pre-migration API after EnsureCreated on a blank SQLite file.
    private const string LegacySchema = """
        CREATE TABLE "Foods" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Foods" PRIMARY KEY,
            "Name" TEXT NOT NULL,
            "Category" TEXT NOT NULL,
            "Key" TEXT NOT NULL
        );
        CREATE TABLE "Photos" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Photos" PRIMARY KEY,
            "ContentType" TEXT NOT NULL,
            "Bytes" BLOB NOT NULL
        );
        CREATE TABLE "Recipes" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Recipes" PRIMARY KEY,
            "Title" TEXT NOT NULL,
            "Minutes" INTEGER NOT NULL,
            "Servings" INTEGER NOT NULL,
            "SortOrder" INTEGER NOT NULL,
            "Image" TEXT NULL,
            "Summary" TEXT NOT NULL,
            "IsOwn" INTEGER NOT NULL,
            "IngredientsJson" TEXT NOT NULL,
            "StepsJson" TEXT NOT NULL
        );
        CREATE TABLE "Pantry" (
            "FoodId" TEXT NOT NULL CONSTRAINT "PK_Pantry" PRIMARY KEY,
            CONSTRAINT "FK_Pantry_Foods_FoodId" FOREIGN KEY ("FoodId") REFERENCES "Foods" ("Id") ON DELETE CASCADE
        );
        CREATE TABLE "Shopping" (
            "FoodId" TEXT NOT NULL CONSTRAINT "PK_Shopping" PRIMARY KEY,
            "Amount" TEXT NOT NULL,
            "Purchased" INTEGER NOT NULL,
            CONSTRAINT "FK_Shopping_Foods_FoodId" FOREIGN KEY ("FoodId") REFERENCES "Foods" ("Id") ON DELETE CASCADE
        );
        CREATE TABLE "Menu" (
            "Date" TEXT NOT NULL,
            "Meal" TEXT NOT NULL,
            "RecipeId" TEXT NOT NULL,
            CONSTRAINT "PK_Menu" PRIMARY KEY ("Date", "Meal"),
            CONSTRAINT "FK_Menu_Recipes_RecipeId" FOREIGN KEY ("RecipeId") REFERENCES "Recipes" ("Id") ON DELETE CASCADE
        );
        CREATE TABLE "Saved" (
            "RecipeId" TEXT NOT NULL CONSTRAINT "PK_Saved" PRIMARY KEY,
            CONSTRAINT "FK_Saved_Recipes_RecipeId" FOREIGN KEY ("RecipeId") REFERENCES "Recipes" ("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX "IX_Foods_Key" ON "Foods" ("Key");
        CREATE INDEX "IX_Menu_RecipeId" ON "Menu" ("RecipeId");
        """;
}
