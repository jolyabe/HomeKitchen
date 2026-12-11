using HomeKitchen.Contracts;

namespace HomeKitchen.Api.Features.Shopping;

internal static class ShoppingEndpoints
{
    internal static void MapShopping(this RouteGroupBuilder api)
    {
        var routes = api.MapGroup("/shopping");
        routes.MapGet("", (ShoppingService shopping) => shopping.GetShopping());
        routes.MapPut("/from-recipe/{id}", async (string id, ShoppingService shopping) =>
            await shopping.AddRecipe(id) ? Results.NoContent() : Results.NotFound());
        routes.MapPost("", async (ShoppingInput input, ShoppingService shopping) =>
        {
            if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 120 || input.Amount?.Length > 50)
                return ApiErrors.Invalid("item", "Введите название продукта и количество.");
            await shopping.AddItem(input);
            return Results.NoContent();
        });
        routes.MapPut("/{id}/status", async (string id, PurchasedInput input, ShoppingService shopping) =>
            await shopping.SetPurchased(id, input.Purchased) ? Results.NoContent() : Results.NotFound());
    }
}
