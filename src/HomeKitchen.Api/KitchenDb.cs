using System.Text.Json;
using HomeKitchen.Contracts;
using Microsoft.EntityFrameworkCore;

namespace HomeKitchen.Api;

internal sealed class KitchenDb(DbContextOptions<KitchenDb> options) : DbContext(options)
{
    internal DbSet<Food> Foods => Set<Food>();
    internal DbSet<Recipe> Recipes => Set<Recipe>();
    internal DbSet<PantryItem> Pantry => Set<PantryItem>();
    internal DbSet<MenuSlot> Menu => Set<MenuSlot>();
    internal DbSet<ShoppingItem> Shopping => Set<ShoppingItem>();
    internal DbSet<SavedRecipe> Saved => Set<SavedRecipe>();
    internal DbSet<Photo> Photos => Set<Photo>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Food>().ToTable("Foods").HasIndex(x => x.Key).IsUnique();
        model.Entity<Recipe>().ToTable("Recipes");
        model.Entity<PantryItem>().ToTable("Pantry").HasKey(x => x.FoodId);
        model.Entity<MenuSlot>().ToTable("Menu").HasKey(x => new { x.Date, x.Meal });
        model.Entity<ShoppingItem>().ToTable("Shopping").HasKey(x => x.FoodId);
        model.Entity<SavedRecipe>().ToTable("Saved").HasKey(x => x.RecipeId);
        model.Entity<Photo>().ToTable("Photos");
        model.Entity<PantryItem>().HasOne<Food>().WithMany().HasForeignKey(x => x.FoodId);
        model.Entity<ShoppingItem>().HasOne(x => x.Food).WithMany().HasForeignKey(x => x.FoodId);
        model.Entity<MenuSlot>().HasOne(x => x.Recipe).WithMany().HasForeignKey(x => x.RecipeId);
        model.Entity<SavedRecipe>().HasOne<Recipe>().WithMany().HasForeignKey(x => x.RecipeId);
    }

    internal static string Normalize(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant().Replace('ё', 'е');
}

internal sealed class Food
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Key { get; set; } = "";
}

internal sealed class Recipe
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public int Minutes { get; set; }
    public int Servings { get; set; }
    public int SortOrder { get; set; } = 100;
    public string? Image { get; set; }
    public string Summary { get; set; } = "";
    public bool IsOwn { get; set; }
    public string IngredientsJson { get; set; } = "[]";
    public string StepsJson { get; set; } = "[]";

    internal RecipeIngredient[] GetIngredients() => JsonSerializer.Deserialize<RecipeIngredient[]>(IngredientsJson)!;
    internal StepDto[] GetSteps() => JsonSerializer.Deserialize<StepDto[]>(StepsJson)!;

    internal void SetContent(IEnumerable<RecipeIngredient> ingredients, IEnumerable<StepDto> steps)
    {
        IngredientsJson = JsonSerializer.Serialize(ingredients);
        StepsJson = JsonSerializer.Serialize(steps);
    }
}

internal sealed record RecipeIngredient(string FoodId, string Name, string Amount);
internal sealed class PantryItem { public string FoodId { get; set; } = ""; }
internal sealed class SavedRecipe { public string RecipeId { get; set; } = ""; }

internal sealed class MenuSlot
{
    public DateOnly Date { get; set; }
    public string Meal { get; set; } = "";
    public string RecipeId { get; set; } = "";
    public Recipe Recipe { get; set; } = null!;
}

internal sealed class ShoppingItem
{
    public string FoodId { get; set; } = "";
    public string Amount { get; set; } = "";
    public bool Purchased { get; set; }
    public Food Food { get; set; } = null!;
}

internal sealed class Photo
{
    public string Id { get; set; } = "";
    public string ContentType { get; set; } = "";
    public byte[] Bytes { get; set; } = [];
}
