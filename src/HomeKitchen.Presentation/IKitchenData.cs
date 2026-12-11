using HomeKitchen.Contracts;

namespace HomeKitchen.Presentation;

public interface IKitchenData
{
    Task<RecipeDto[]> Recipes(string query = "", bool quick = false, bool own = false, CancellationToken token = default);
    Task<RecipeDto> Recipe(string id);
    Task<RecipeDto[]> Collection();
    Task<FoodDto[]> Foods();
    Task<ShoppingDto[]> Shopping();
    Task<MenuDto[]> Menu(DateOnly week);
    Task SetPantry(string foodId, bool present);
    Task SetMenu(DateOnly date, string meal, string recipeId, string? expectedRecipeId);
    Task SaveToCollection(string id, bool saved);
    Task AddShopping(string name, string amount);
    Task SetPurchased(string id, bool purchased);
    Task AddRecipeShopping(string recipeId);
    Task SaveRecipe(string? id, RecipeInput input);
    Task<string> UploadPhoto(byte[] bytes);
    PhotoResource Photo(string path);
}

public readonly record struct PhotoResource(Uri? Uri = null, byte[]? Bytes = null);
