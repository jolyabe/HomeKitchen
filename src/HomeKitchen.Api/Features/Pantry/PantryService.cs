using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api.Features.Pantry;

internal sealed class PantryService(KitchenDb db)
{
    internal async Task<FoodDto[]> GetFoods()
    {
        var pantry = await GetPresentFoodIds();
        var foods = await db.Foods.AsNoTracking().ToListAsync();
        var initialOrder = new[] { "eggs", "cheese", "tomato", "butter" };
        return foods.OrderBy(x => Array.IndexOf(initialOrder, x.Id) is var order && order >= 0 ? order : int.MaxValue)
            .ThenBy(x => x.Name, StringComparer.CurrentCulture)
            .Select(x => new FoodDto(x.Id, x.Name, x.Category, pantry.Contains(x.Id))).ToArray();
    }

    internal async Task<bool> ChangePresence(string foodId, bool present)
    {
        if (!await db.Foods.AnyAsync(x => x.Id == foodId))
            return false;
        if (present)
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Pantry (FoodId) VALUES ({foodId}) ON CONFLICT DO NOTHING");
        else
            await db.Pantry.Where(x => x.FoodId == foodId).ExecuteDeleteAsync();
        return true;
    }

    internal async Task<HashSet<string>> GetPresentFoodIds() =>
        (await db.Pantry.Select(x => x.FoodId).ToListAsync()).ToHashSet();
}
