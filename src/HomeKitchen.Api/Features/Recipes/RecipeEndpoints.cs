using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api.Features.Recipes;

internal static class RecipeEndpoints
{
    internal static void MapRecipes(this RouteGroupBuilder api)
    {
        var routes = api.MapGroup("/recipes");
        routes.MapGet("", (string? q, int? maxMinutes, string? match, bool? own, RecipeCatalog catalog) =>
            catalog.FindRecipes(q, maxMinutes, match, ownOnly: own == true));
        routes.MapGet("/{id}", async (string id, RecipeCatalog catalog) =>
            await catalog.GetRecipe(id) is { } recipe ? Results.Ok(recipe) : Results.NotFound());
        routes.MapPost("", (RecipeInput input, RecipeCatalog catalog, KitchenDb db) =>
            SaveRecipe(null, input, catalog, db));
        routes.MapPut("/{id}", (string id, RecipeInput input, RecipeCatalog catalog, KitchenDb db) =>
            SaveRecipe(id, input, catalog, db));

        var book = api.MapGroup("/book/quick-dinners");
        book.MapGet("", (RecipeCatalog catalog) => catalog.FindRecipes(savedOnly: true));
        book.MapPut("/{id}", async (string id, SavedInput input, RecipeCatalog catalog) =>
            await catalog.SetSaved(id, input.Saved) ? Results.NoContent() : Results.NotFound());
    }

    private static async Task<IResult> SaveRecipe(string? id, RecipeInput input, RecipeCatalog catalog, KitchenDb db)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 160 ||
            input.Minutes is < 1 or > 600 || input.Servings is < 1 or > 50 ||
            input.Ingredients is not { Length: >= 1 and <= 40 } ||
            input.Ingredients.Any(x => x is null || string.IsNullOrWhiteSpace(x.Name) || x.Name.Length > 120 || x.Amount?.Length > 50) ||
            input.Steps is not { Length: >= 1 and <= 30 } ||
            input.Steps.Any(x => x is null || string.IsNullOrWhiteSpace(x.Title) || x.Title.Length > 120 ||
                string.IsNullOrWhiteSpace(x.Instruction) || x.Instruction.Length > 1200))
            return ApiErrors.Invalid("recipe", "Укажите название, время, порции, ингредиенты и шаги.");

        if (input.PhotoId is not null && !await db.Photos.AnyAsync(x => x.Id == input.PhotoId))
            return ApiErrors.Invalid("photo", "Не удалось найти выбранное фото.");

        var recipe = await catalog.SaveRecipe(id, input);
        if (recipe is null)
            return Results.NotFound();
        return id is null ? Results.Created($"/api/recipes/{recipe.Id}", recipe) : Results.Ok(recipe);
    }
}
