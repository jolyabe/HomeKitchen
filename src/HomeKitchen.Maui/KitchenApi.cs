using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using HomeKitchen.Contracts;
using HomeKitchen.Presentation;

namespace HomeKitchen.Maui;

internal sealed class KitchenApi(string baseAddress) : IKitchenData
{
    private readonly HttpClient http = new()
    {
        BaseAddress = new Uri(baseAddress.TrimEnd('/') + "/", UriKind.Absolute),
        Timeout = TimeSpan.FromSeconds(10),
    };

    public PhotoResource Photo(string path) => new(new Uri(http.BaseAddress!, path.TrimStart('/')));

    public Task<RecipeDto[]> Recipes(string query = "", bool quick = false, bool own = false, CancellationToken token = default)
    {
        var path = $"api/recipes?q={Uri.EscapeDataString(query)}&own={own}";
        return Get<RecipeDto[]>(quick ? path + "&maxMinutes=20" : path, token);
    }

    public Task<RecipeDto> Recipe(string id) => Get<RecipeDto>($"api/recipes/{id}");
    public Task<RecipeDto[]> Collection() => Get<RecipeDto[]>("api/book/quick-dinners");
    public Task<FoodDto[]> Foods() => Get<FoodDto[]>("api/ingredients");
    public Task<ShoppingDto[]> Shopping() => Get<ShoppingDto[]>("api/shopping");
    public Task<MenuDto[]> Menu(DateOnly week) => Get<MenuDto[]>($"api/menu?from={week:yyyy-MM-dd}");

    public Task SetPantry(string foodId, bool present) =>
        Write(HttpMethod.Put, $"api/pantry/{foodId}", new PresenceInput(present));
    public Task SetMenu(DateOnly date, string meal, string recipeId, string? expectedRecipeId) =>
        Write(HttpMethod.Put, $"api/menu/{date:yyyy-MM-dd}/{meal}", new MenuChange(recipeId, expectedRecipeId));
    public Task SaveToCollection(string id, bool saved) =>
        Write(HttpMethod.Put, $"api/book/quick-dinners/{id}", new SavedInput(saved));
    public Task AddShopping(string name, string amount) => Write(HttpMethod.Post, "api/shopping", new ShoppingInput(name, amount));
    public Task SetPurchased(string id, bool purchased) =>
        Write(HttpMethod.Put, $"api/shopping/{id}/status", new PurchasedInput(purchased));
    public Task AddRecipeShopping(string recipeId) => Write(HttpMethod.Put, $"api/shopping/from-recipe/{recipeId}");
    public Task SaveRecipe(string? id, RecipeInput input) =>
        Write(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/recipes" : $"api/recipes/{id}", input);

    public async Task<string> UploadPhoto(byte[] bytes)
    {
        using var content = new ByteArrayContent(bytes);
        using var response = await http.PostAsync("api/photos", content);
        await Check(response);
        var photo = await response.Content.ReadFromJsonAsync(KitchenJsonContext.Default.PhotoDto);
        return photo?.Id ?? throw new HttpRequestException("Сервер не вернул фотографию.");
    }

    private async Task<T> Get<T>(string path, CancellationToken token = default)
    {
        using var response = await http.GetAsync(path, token);
        await Check(response);
        return (T?)await response.Content.ReadFromJsonAsync(typeof(T), KitchenJsonContext.Default, token)
            ?? throw new HttpRequestException("Сервер вернул пустой ответ.");
    }

    private async Task Write<T>(HttpMethod method, string path, T input)
    {
        using var content = JsonContent.Create(input, KitchenJsonContext.Default.GetTypeInfo(typeof(T))!);
        using var request = new HttpRequestMessage(method, path) { Content = content };
        using var response = await http.SendAsync(request);
        await Check(response);
    }

    private async Task Write(HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, path);
        using var response = await http.SendAsync(request);
        await Check(response);
    }

    private static async Task Check(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest &&
            response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (json.RootElement.TryGetProperty("errors", out var errors))
                foreach (var field in errors.EnumerateObject())
                    foreach (var reason in field.Value.EnumerateArray())
                        if (reason.GetString() is { } message)
                            throw new InvalidOperationException(message);
        }
        response.EnsureSuccessStatusCode();
    }
}

internal sealed record MenuChange(string RecipeId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? ExpectedRecipeId);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RecipeDto))]
[JsonSerializable(typeof(RecipeDto[]))]
[JsonSerializable(typeof(FoodDto[]))]
[JsonSerializable(typeof(ShoppingDto[]))]
[JsonSerializable(typeof(MenuDto[]))]
[JsonSerializable(typeof(PhotoDto))]
[JsonSerializable(typeof(PresenceInput))]
[JsonSerializable(typeof(MenuChange))]
[JsonSerializable(typeof(ShoppingInput))]
[JsonSerializable(typeof(PurchasedInput))]
[JsonSerializable(typeof(SavedInput))]
[JsonSerializable(typeof(RecipeInput))]
internal sealed partial class KitchenJsonContext : JsonSerializerContext;
