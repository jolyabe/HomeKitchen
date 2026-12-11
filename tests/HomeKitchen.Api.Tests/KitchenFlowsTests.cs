using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HomeKitchen.Api.Tests;

public sealed class KitchenFlowsTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("home-kitchen-test-").FullName;

    [Fact]
    public async Task Recipes_filter_by_search_time_and_current_pantry()
    {
        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        var matches = await Read(http, "/api/recipes?maxMinutes=20&match=missing");
        Assert.Equal("toast", Assert.Single(matches.EnumerateArray()).GetProperty("id").GetString());

        using var put = await http.PutAsJsonAsync("/api/pantry/bread", new { present = true });
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var ready = await Read(http, "/api/recipes?q=тосты&match=ready");
        Assert.Equal("toast", Assert.Single(ready.EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Menu_and_shopping_survive_restart_without_duplicate_purchases()
    {
        using (var factory = CreateFactory())
        using (var http = factory.CreateClient())
        {
            (await http.PutAsJsonAsync("/api/menu/2026-12-09/dinner", new { recipeId = "toast" })).EnsureSuccessStatusCode();
            (await http.PutAsync("/api/shopping/from-recipe/toast", null)).EnsureSuccessStatusCode();
            (await http.PutAsync("/api/shopping/from-recipe/toast", null)).EnsureSuccessStatusCode();
            var item = Assert.Single((await Read(http, "/api/shopping")).EnumerateArray());
            Assert.Equal("Хлеб", item.GetProperty("name").GetString());
            var id = item.GetProperty("id").GetString();
            (await http.PutAsJsonAsync($"/api/shopping/{id}/status", new { purchased = true })).EnsureSuccessStatusCode();
        }

        using var reopened = CreateFactory();
        using var restartedHttp = reopened.CreateClient();
        var week = await Read(restartedHttp, "/api/menu?from=2026-12-07");
        Assert.Contains(week.EnumerateArray(), entry =>
            entry.GetProperty("date").GetString() == "2026-12-09" &&
            entry.GetProperty("recipeId").GetString() == "toast");
        Assert.True(Assert.Single((await Read(restartedHttp, "/api/shopping")).EnumerateArray()).GetProperty("purchased").GetBoolean());
    }

    [Fact]
    public async Task Two_writes_to_an_observed_empty_menu_slot_have_one_winner()
    {
        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        const string slot = "/api/menu/2025-08-03/lunch";

        var writes = await Task.WhenAll(
            http.PutAsJsonAsync(slot, new { recipeId = "toast", expectedRecipeId = (string?)null }),
            http.PutAsJsonAsync(slot, new { recipeId = "pasta", expectedRecipeId = (string?)null }));
        using var toast = writes[0];
        using var pasta = writes[1];

        Assert.Single(writes, x => x.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(writes, x => x.StatusCode == HttpStatusCode.PreconditionFailed);
        var entry = Assert.Single((await Read(http, "/api/menu?from=2025-08-03")).EnumerateArray());
        Assert.Equal(toast.IsSuccessStatusCode ? "toast" : "pasta", entry.GetProperty("recipeId").GetString());
    }

    [Fact]
    public async Task Conditional_menu_replacement_refuses_a_stale_observation()
    {
        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        const string slot = "/api/menu/2025-08-03/dinner";
        using var initial = await http.PutAsJsonAsync(slot, new { recipeId = "toast" });
        Assert.Equal(HttpStatusCode.NoContent, initial.StatusCode);
        using var replacement = await http.PutAsJsonAsync(slot, new { recipeId = "pasta", expectedRecipeId = "toast" });
        Assert.Equal(HttpStatusCode.NoContent, replacement.StatusCode);

        using var stale = await http.PutAsJsonAsync(slot, new { recipeId = "omelet", expectedRecipeId = "toast" });
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        var entry = Assert.Single((await Read(http, "/api/menu?from=2025-08-03")).EnumerateArray());
        Assert.Equal("pasta", entry.GetProperty("recipeId").GetString());
    }

    [Fact]
    public async Task A_purchased_ingredient_can_return_to_shopping_with_a_new_amount()
    {
        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        (await http.PostAsJsonAsync("/api/shopping", new { name = "Хлеб", amount = "4 ломтика" })).EnsureSuccessStatusCode();
        (await http.PutAsJsonAsync("/api/shopping/bread/status", new { purchased = true })).EnsureSuccessStatusCode();
        (await http.PostAsJsonAsync("/api/shopping", new { name = "Хлеб", amount = "1 батон" })).EnsureSuccessStatusCode();

        var item = Assert.Single((await Read(http, "/api/shopping")).EnumerateArray());
        Assert.False(item.GetProperty("purchased").GetBoolean());
        Assert.Equal("1 батон", item.GetProperty("amount").GetString());
    }

    [Fact]
    public async Task A_new_recipe_can_be_created_saved_and_opened_from_the_collection()
    {
        using var factory = CreateFactory();
        using var http = factory.CreateClient();
        using var created = await http.PostAsJsonAsync("/api/recipes", new
        {
            title = "Домашний салат",
            minutes = 10,
            servings = 2,
            ingredients = new[] { new { name = "Огурцы", amount = "2 шт." } },
            steps = new[] { new { title = "Подготовьте овощи", instruction = "Нарежьте огурцы." } }
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        (await http.PutAsJsonAsync($"/api/book/quick-dinners/{id}", new { saved = true })).EnsureSuccessStatusCode();
        var saved = Assert.Single((await Read(http, "/api/book/quick-dinners")).EnumerateArray());
        Assert.Equal("Домашний салат", saved.GetProperty("title").GetString());
        Assert.Equal("Нарежьте огурцы.", (await Read(http, $"/api/recipes/{id}")).GetProperty("steps")[0].GetProperty("instruction").GetString());
    }

    private WebApplicationFactory<Program> CreateFactory() => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder => builder.UseSetting("Kitchen:DatabasePath", Path.Combine(directory, "test.db")));

    private static Task<JsonElement> Read(HttpClient http, string path) => http.GetFromJsonAsync<JsonElement>(path);

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(directory, recursive: true);
    }
}
