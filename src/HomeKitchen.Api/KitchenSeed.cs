using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api;

internal static class KitchenSeed
{
    internal static async Task PopulateEmptyDatabase(KitchenDb db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Recipes.AnyAsync() || await db.Foods.AnyAsync() || await db.Photos.AnyAsync())
            return;

        var foods = KitchenSamples.Foods();
        db.Foods.AddRange(foods.Select(x => new Food
        {
            Id = x.Id, Name = x.Name, Category = x.Category, Key = KitchenDb.Normalize(x.Name),
        }));
        db.Pantry.AddRange(foods.Where(x => x.Present).Select(x => new PantryItem { FoodId = x.Id }));
        db.Recipes.AddRange(KitchenSamples.Recipes().Select(Recipe));
        db.Menu.AddRange(KitchenSamples.Menu(DateOnly.FromDateTime(DateTime.Today)).Select(x =>
            new MenuSlot { Date = x.Date, Meal = x.Meal, RecipeId = x.RecipeId }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static Recipe Recipe(RecipeDto data, int index)
    {
        var recipe = new Recipe
        {
            Id = data.Id, Title = data.Title, Minutes = data.Minutes, Servings = data.Servings,
            Image = data.Image, SortOrder = index, Summary = data.Summary,
        };
        recipe.SetContent(data.Ingredients.Select(x => new RecipeIngredient(x.FoodId, x.Name, x.Amount)), data.Steps);
        return recipe;
    }
}
