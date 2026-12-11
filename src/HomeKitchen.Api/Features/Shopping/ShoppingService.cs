using HomeKitchen.Api.Features.Pantry;
using HomeKitchen.Api.Features.Recipes;
using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api.Features.Shopping;

internal sealed class ShoppingService(KitchenDb db, FoodCatalog foods, RecipeCatalog recipes)
{
    internal Task<List<ShoppingDto>> GetShopping() =>
        db.Shopping.AsNoTracking().OrderBy(x => x.Food.Name)
            .Select(x => new ShoppingDto(x.FoodId, x.Food.Name, x.Amount, x.Purchased)).ToListAsync();

    internal async Task AddItem(ShoppingInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var food = await foods.FindOrCreate(input.Name);
        await db.SaveChangesAsync();
        await InsertItem(food.Id, input.Amount?.Trim() ?? "", replaceAmount: true);
        await transaction.CommitAsync();
    }

    internal async Task<bool> AddRecipe(string id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var recipe = await recipes.GetRecipe(id);
        if (recipe is null)
            return false;

        foreach (var ingredient in recipe.Ingredients.Where(x => !x.AtHome))
            await InsertItem(ingredient.FoodId, ingredient.Amount);
        await transaction.CommitAsync();
        return true;
    }

    internal async Task<bool> SetPurchased(string id, bool purchased) =>
        await db.Shopping.Where(x => x.FoodId == id).ExecuteUpdateAsync(set => set.SetProperty(x => x.Purchased, purchased)) > 0;

    private Task InsertItem(string foodId, string amount, bool replaceAmount = false) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO Shopping (FoodId, Amount, Purchased) VALUES ({foodId}, {amount}, 0)
        ON CONFLICT(FoodId) DO UPDATE SET Amount = excluded.Amount, Purchased = 0
        WHERE Shopping.Purchased = 1 OR {replaceAmount}
        """);
}
