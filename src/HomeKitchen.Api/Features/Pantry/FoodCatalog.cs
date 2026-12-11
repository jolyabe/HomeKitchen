using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api.Features.Pantry;

internal sealed class FoodCatalog(KitchenDb db)
{
    internal async Task<Food> FindOrCreate(string name)
    {
        var key = KitchenDb.Normalize(name);
        if (key == "помидор")
            key = "помидоры";
        var existing = db.Foods.Local.FirstOrDefault(x => x.Key == key)
            ?? await db.Foods.SingleOrDefaultAsync(x => x.Key == key);
        if (existing is not null)
            return existing;
        var food = new Food { Id = Guid.NewGuid().ToString("N"), Name = name.Trim(), Key = key, Category = "Другие продукты" };
        db.Foods.Add(food);
        return food;
    }
}
