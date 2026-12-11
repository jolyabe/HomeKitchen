using HomeKitchen.Contracts;

namespace HomeKitchen.Api.Features.Pantry;

internal static class PantryEndpoints
{
    internal static void MapPantry(this RouteGroupBuilder api)
    {
        api.MapGet("/ingredients", (PantryService pantry) => pantry.GetFoods());
        api.MapPut("/pantry/{foodId}", async (string foodId, PresenceInput input, PantryService pantry) =>
            await pantry.ChangePresence(foodId, input.Present) ? Results.NoContent() : Results.NotFound());
    }
}
