using System.Net;
using HomeKitchen.Contracts;

namespace HomeKitchen.Presentation.Tests;

public sealed class DemoKitchenTests
{
    private static readonly DateOnly Wednesday = new(2026, 12, 9);

    [Fact]
    public async Task Seeded_recipe_can_be_planned_bought_and_saved_in_demo_mode()
    {
        var kitchen = new DemoKitchen(Wednesday);
        var toast = Assert.Single(await kitchen.Recipes("тосты", quick: true));
        Assert.Equal("bread", Assert.Single(toast.Ingredients, i => !i.AtHome).FoodId);

        await kitchen.SetMenu(Wednesday, Meals.Dinner, toast.Id, expectedRecipeId: null);
        await kitchen.AddRecipeShopping(toast.Id);
        var bread = Assert.Single(await kitchen.Shopping());
        Assert.Equal("4 ломтика", bread.Amount);
        await kitchen.SetPurchased(bread.Id, true);
        await kitchen.SaveToCollection(toast.Id, true);

        Assert.Contains(await kitchen.Menu(Wednesday.AddDays(-2)), x => x.Meal == Meals.Dinner && x.RecipeId == "toast" && x.Date == Wednesday);
        Assert.True(Assert.Single(await kitchen.Shopping()).Purchased);
        Assert.Equal("toast", Assert.Single(await kitchen.Collection()).Id);
        Assert.Empty(await new DemoKitchen(Wednesday).Shopping());
    }

    [Fact]
    public async Task Demo_waits_for_confirmation_before_overwriting_an_occupied_meal()
    {
        var kitchen = new DemoKitchen(Wednesday);
        await kitchen.SetMenu(Wednesday, Meals.Dinner, "toast", null);

        var conflict = await Assert.ThrowsAsync<HttpRequestException>(() =>
            kitchen.SetMenu(Wednesday, Meals.Dinner, "pasta", null));
        Assert.Equal(HttpStatusCode.PreconditionFailed, conflict.StatusCode);

        await kitchen.SetMenu(Wednesday, Meals.Dinner, "pasta", "toast");
        Assert.Equal("pasta", Assert.Single(await kitchen.Menu(Wednesday), x => x.Meal == Meals.Dinner).RecipeId);
    }

    [Fact]
    public async Task User_recipe_changes_pantry_status_and_keeps_its_image_in_demo()
    {
        var kitchen = new DemoKitchen(Wednesday);
        byte[] image = [255, 216, 255, 217];
        var photoId = await kitchen.UploadPhoto(image);
        await kitchen.SaveRecipe(null, new RecipeInput("Яблочный салат", 9, 2, photoId,
            [new IngredientInput("Яблоко", "2 шт.")], [new StepDto("Подготовить", "Нарезать яблоко")]));
        var recipe = Assert.Single(await kitchen.Recipes(own: true));
        Assert.False(Assert.Single(recipe.Ingredients).AtHome);
        await kitchen.SetPantry("apple", true);
        Assert.True(Assert.Single((await kitchen.Recipe(recipe.Id)).Ingredients).AtHome);
        Assert.Equal(image, kitchen.Photo(recipe.Image!).Bytes);
    }
}
