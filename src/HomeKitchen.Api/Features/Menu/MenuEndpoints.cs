using System.Text.Json;
using HomeKitchen.Contracts;

namespace HomeKitchen.Api.Features.Menu;

internal static class MenuEndpoints
{
    internal static void MapMenu(this RouteGroupBuilder api)
    {
        var routes = api.MapGroup("/menu");
        routes.MapGet("", async (DateOnly from, MenuService menu) => from.Year is >= 1900 and <= 9998
            ? Results.Ok(await menu.GetWeek(from))
            : ApiErrors.Invalid("date", "Некорректная дата."));
        routes.MapPut("/{date}/{meal}", SetSlot);
    }

    private static async Task<IResult> SetSlot(DateOnly date, string meal, MenuUpdate input, MenuService menu)
    {
        if (!Meals.IsValid(meal) || date.Year is < 1900 or > 9998)
            return ApiErrors.Invalid("menu", "Проверьте день и приём пищи.");

        // A missing property keeps the original unconditional PUT. An explicit null requires an empty slot.
        if (input.ExpectedRecipeId.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null or JsonValueKind.String))
            return ApiErrors.Invalid("expectedRecipeId", "Укажите рецепт, который сейчас стоит в меню.");

        var expectation = input.ExpectedRecipeId.ValueKind == JsonValueKind.Undefined
            ? null
            : new MenuExpectation(input.ExpectedRecipeId.GetString());

        return (await menu.SetSlot(date, meal, input.RecipeId, expectation)) switch
        {
            MenuWriteResult.Updated => Results.NoContent(),
            MenuWriteResult.RecipeNotFound => Results.NotFound(),
            MenuWriteResult.SlotChanged => Results.StatusCode(StatusCodes.Status412PreconditionFailed),
            _ => throw new InvalidOperationException("Unknown menu write result."),
        };
    }

    private sealed record MenuUpdate(string RecipeId, JsonElement ExpectedRecipeId = default);
}
