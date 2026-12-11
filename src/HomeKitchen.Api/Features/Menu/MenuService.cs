using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api.Features.Menu;

internal sealed class MenuService(KitchenDb db)
{
    internal Task<List<MenuDto>> GetWeek(DateOnly from) =>
        db.Menu.AsNoTracking().Where(x => x.Date >= from && x.Date < from.AddDays(7))
            .OrderBy(x => x.Date).ThenBy(x => x.Meal)
            .Select(x => new MenuDto(x.Date, x.Meal, x.RecipeId, x.Recipe.Title)).ToListAsync();

    internal async Task<MenuWriteResult> SetSlot(DateOnly date, string meal, string recipeId, MenuExpectation? expectation)
    {
        if (!await db.Recipes.AnyAsync(x => x.Id == recipeId))
            return MenuWriteResult.RecipeNotFound;

        if (expectation is null)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Menu (Date, Meal, RecipeId) VALUES ({date}, {meal}, {recipeId})
                ON CONFLICT(Date, Meal) DO UPDATE SET RecipeId = excluded.RecipeId
                """);
            return MenuWriteResult.Updated;
        }

        var updated = expectation.RecipeId is null
            ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Menu (Date, Meal, RecipeId) VALUES ({date}, {meal}, {recipeId})
                ON CONFLICT(Date, Meal) DO NOTHING
                """)
            : await db.Menu.Where(x => x.Date == date && x.Meal == meal && x.RecipeId == expectation.RecipeId)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.RecipeId, recipeId));
        return updated > 0 ? MenuWriteResult.Updated : MenuWriteResult.SlotChanged;
    }
}

internal sealed record MenuExpectation(string? RecipeId);

internal enum MenuWriteResult
{
    Updated,
    RecipeNotFound,
    SlotChanged,
}
