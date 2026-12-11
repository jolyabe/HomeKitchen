namespace HomeKitchen.Contracts;

public sealed record FoodDto(string Id, string Name, string Category, bool Present);
public sealed record IngredientDto(string FoodId, string Name, string Amount, bool AtHome);
public sealed record StepDto(string Title, string Instruction);
public sealed record RecipeDto(string Id, string Title, int Minutes, int Servings, string? Image,
    string Summary, bool IsOwn, bool IsSaved, IngredientDto[] Ingredients, StepDto[] Steps);
public sealed record IngredientInput(string Name, string Amount);
public sealed record RecipeInput(string Title, int Minutes, int Servings, string? PhotoId,
    IngredientInput[] Ingredients, StepDto[] Steps);
public sealed record MenuDto(DateOnly Date, string Meal, string RecipeId, string RecipeTitle);
public sealed record ShoppingDto(string Id, string Name, string Amount, bool Purchased);
public sealed record PresenceInput(bool Present);
public sealed record MenuInput(string RecipeId);
public sealed record ShoppingInput(string Name, string Amount);
public sealed record PurchasedInput(bool Purchased);
public sealed record SavedInput(bool Saved);
public sealed record PhotoDto(string Id);

public static class Meals
{
    public const string Breakfast = "breakfast";
    public const string Lunch = "lunch";
    public const string Dinner = "dinner";
    public static bool IsValid(string value) => value is Breakfast or Lunch or Dinner;
}
