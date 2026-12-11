using HomeKitchen.Api.Features.Pantry;
using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api.Features.Recipes;

internal sealed class RecipeCatalog(KitchenDb db, FoodCatalog foods, PantryService pantry)
{
    internal async Task<RecipeDto[]> FindRecipes(string? query = null, int? maxMinutes = null, string? match = null,
        bool savedOnly = false, bool ownOnly = false)
    {
        var records = db.Recipes.AsNoTracking().AsQueryable();
        if (maxMinutes.HasValue)
            records = records.Where(x => x.Minutes <= maxMinutes.Value);
        if (ownOnly)
            records = records.Where(x => x.IsOwn);
        if (savedOnly)
            records = records.Where(x => db.Saved.Any(y => y.RecipeId == x.Id));

        var recipes = await records.OrderBy(x => x.SortOrder).ThenBy(x => x.Title).ToListAsync();
        var needle = KitchenDb.Normalize(query ?? "");
        var present = await pantry.GetPresentFoodIds();
        var saved = (await db.Saved.Select(x => x.RecipeId).ToListAsync()).ToHashSet();
        return recipes.Where(x => KitchenDb.Normalize(x.Title).Contains(needle, StringComparison.Ordinal))
            .Select(x => Map(x, present, saved.Contains(x.Id)))
            .Where(x => match switch
            {
                "ready" => x.Ingredients.All(i => i.AtHome),
                "missing" => x.Ingredients.Any(i => !i.AtHome),
                _ => true,
            }).ToArray();
    }

    internal async Task<RecipeDto?> GetRecipe(string id)
    {
        var recipe = await db.Recipes.FindAsync(id);
        return recipe is null ? null : Map(recipe, await pantry.GetPresentFoodIds(), await db.Saved.AnyAsync(x => x.RecipeId == id));
    }

    internal async Task<RecipeDto?> SaveRecipe(string? id, RecipeInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var recipe = id is null
            ? new Recipe { Id = Guid.NewGuid().ToString("N"), IsOwn = true }
            : await db.Recipes.SingleOrDefaultAsync(x => x.Id == id && x.IsOwn);
        if (recipe is null)
            return null;

        var ingredients = new List<RecipeIngredient>();
        foreach (var ingredient in input.Ingredients)
        {
            var food = await foods.FindOrCreate(ingredient.Name);
            ingredients.Add(new(food.Id, ingredient.Name.Trim(), ingredient.Amount?.Trim() ?? ""));
        }

        recipe.Title = input.Title.Trim();
        recipe.Minutes = input.Minutes;
        recipe.Servings = input.Servings;
        recipe.Image = input.PhotoId is not null ? $"/api/photos/{input.PhotoId}" : recipe.Image;
        recipe.Summary = input.Steps[0].Instruction.Trim();
        recipe.SetContent(ingredients, input.Steps.Select(s => new StepDto(s.Title.Trim(), s.Instruction.Trim())));
        if (id is null)
            db.Recipes.Add(recipe);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return await GetRecipe(recipe.Id);
    }

    internal async Task<bool> SetSaved(string recipeId, bool saved)
    {
        if (!await db.Recipes.AnyAsync(x => x.Id == recipeId))
            return false;
        if (saved)
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Saved (RecipeId) VALUES ({recipeId}) ON CONFLICT DO NOTHING");
        else
            await db.Saved.Where(x => x.RecipeId == recipeId).ExecuteDeleteAsync();
        return true;
    }

    private static RecipeDto Map(Recipe recipe, HashSet<string> pantry, bool saved) =>
        new(recipe.Id, recipe.Title, recipe.Minutes, recipe.Servings, recipe.Image, recipe.Summary, recipe.IsOwn, saved,
            recipe.GetIngredients().Select(i => new IngredientDto(i.FoodId, i.Name, i.Amount, pantry.Contains(i.FoodId))).ToArray(),
            recipe.GetSteps());
}
