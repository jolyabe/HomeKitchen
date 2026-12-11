using System.Net;
using HomeKitchen.Contracts;

namespace HomeKitchen.Presentation;

public sealed class DemoKitchen(DateOnly today) : IKitchenData
{
    private readonly Dictionary<string, FoodDto> foods = KitchenSamples.Foods().ToDictionary(x => x.Id);
    private readonly List<RecipeDto> recipes = [..KitchenSamples.Recipes()];
    private readonly Dictionary<(DateOnly Date, string Meal), string> menu = KitchenSamples.Menu(today)
        .ToDictionary(x => (x.Date, x.Meal), x => x.RecipeId);
    private readonly Dictionary<string, ShoppingDto> shopping = new();
    private readonly HashSet<string> collection = [];
    private readonly Dictionary<string, byte[]> photos = new();

    public Task<RecipeDto[]> Recipes(string query = "", bool quick = false, bool own = false, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var term = Key(query);
        return Task.FromResult(recipes.Where(x => (!quick || x.Minutes <= 20) &&
            (!own || x.IsOwn) && Key(x.Title).Contains(term, StringComparison.Ordinal))
            .Select(Snapshot).ToArray());
    }

    public Task<RecipeDto> Recipe(string id) => Task.FromResult(Snapshot(RequiredRecipe(id)));
    public Task<RecipeDto[]> Collection() => Task.FromResult(recipes.Where(x => collection.Contains(x.Id)).Select(Snapshot).ToArray());
    public Task<FoodDto[]> Foods() => Task.FromResult(foods.Values.ToArray());
    public Task<ShoppingDto[]> Shopping() => Task.FromResult(shopping.Values.OrderBy(x => x.Name).ToArray());

    public Task<MenuDto[]> Menu(DateOnly week) =>
        Task.FromResult(menu
            .Where(x => x.Key.Date.DayNumber - week.DayNumber is >= 0 and < 7)
            .OrderBy(x => x.Key.Date).ThenBy(x => x.Key.Meal)
            .Select(x => new MenuDto(x.Key.Date, x.Key.Meal, x.Value, RequiredRecipe(x.Value).Title)).ToArray());

    public Task SetPantry(string foodId, bool present)
    {
        if (!foods.TryGetValue(foodId, out var item))
            throw Missing("Продукт не найден.");
        foods[foodId] = item with { Present = present };
        return Task.CompletedTask;
    }

    public Task SetMenu(DateOnly date, string meal, string recipeId, string? expectedRecipeId)
    {
        if (!Meals.IsValid(meal))
            throw new InvalidOperationException("Проверьте приём пищи.");
        RequiredRecipe(recipeId);
        var slot = (date, meal);
        if (menu.GetValueOrDefault(slot) != expectedRecipeId)
            throw new HttpRequestException("Приём пищи уже был изменён.", null, HttpStatusCode.PreconditionFailed);
        menu[slot] = recipeId;
        return Task.CompletedTask;
    }

    public Task SaveToCollection(string id, bool saved)
    {
        RequiredRecipe(id);
        if (saved)
            collection.Add(id);
        else
            collection.Remove(id);
        return Task.CompletedTask;
    }

    public Task AddShopping(string name, string amount)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120 || amount.Length > 50)
            throw new InvalidOperationException("Введите название продукта и количество.");
        QueuePurchase(FindOrCreateFood(name), amount.Trim(), replaceAmount: true);
        return Task.CompletedTask;
    }

    public Task SetPurchased(string id, bool purchased)
    {
        if (!shopping.TryGetValue(id, out var item))
            throw Missing("Покупка не найдена.");
        shopping[id] = item with { Purchased = purchased };
        return Task.CompletedTask;
    }

    public Task AddRecipeShopping(string recipeId)
    {
        foreach (var ingredient in RequiredRecipe(recipeId).Ingredients.Where(i => !foods[i.FoodId].Present))
            QueuePurchase(foods[ingredient.FoodId], ingredient.Amount, replaceAmount: false);
        return Task.CompletedTask;
    }

    public Task SaveRecipe(string? id, RecipeInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 160 ||
            input.Minutes is < 1 or > 600 || input.Servings is < 1 or > 50 ||
            input.Ingredients is not { Length: >= 1 and <= 40 } ||
            input.Ingredients.Any(x => string.IsNullOrWhiteSpace(x.Name) || x.Name.Length > 120 || x.Amount.Length > 50) ||
            input.Steps is not { Length: >= 1 and <= 30 } ||
            input.Steps.Any(x => string.IsNullOrWhiteSpace(x.Title) || x.Title.Length > 120 ||
                string.IsNullOrWhiteSpace(x.Instruction) || x.Instruction.Length > 1200))
            throw new InvalidOperationException("Укажите название, время, порции, ингредиенты и шаги.");

        var original = id is null ? null : RequiredRecipe(id);
        if (original is { IsOwn: false })
            throw Missing("Этот рецепт можно только просматривать.");
        if (input.PhotoId is not null && !photos.ContainsKey(input.PhotoId))
            throw new InvalidOperationException("Не удалось найти выбранное фото.");

        var ingredients = input.Ingredients.Select(x =>
        {
            var food = FindOrCreateFood(x.Name);
            return new IngredientDto(food.Id, x.Name.Trim(), x.Amount.Trim(), food.Present);
        }).ToArray();
        var steps = input.Steps.Select(x => new StepDto(x.Title.Trim(), x.Instruction.Trim())).ToArray();
        var image = input.PhotoId is null ? original?.Image : $"/api/photos/{input.PhotoId}";
        var recipe = new RecipeDto(id ?? Guid.NewGuid().ToString("N"), input.Title.Trim(), input.Minutes,
            input.Servings, image, steps[0].Instruction, true, false, ingredients, steps);
        if (original is null)
            recipes.Add(recipe);
        else
            recipes[recipes.IndexOf(original)] = recipe;
        return Task.CompletedTask;
    }

    public Task<string> UploadPhoto(byte[] bytes)
    {
        ReadOnlySpan<byte> content = bytes;
        if (bytes.Length > 5 * 1024 * 1024 ||
            (!content.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
             !content.StartsWith(new byte[] { 255, 216, 255 })))
            throw new InvalidOperationException("Выберите фотографию JPEG или PNG размером до 5 МБ.");
        var id = Guid.NewGuid().ToString("N");
        photos.Add(id, bytes.ToArray());
        return Task.FromResult(id);
    }

    public PhotoResource Photo(string path) => new(Bytes: photos.GetValueOrDefault(path.Split('/')[^1]));

    private RecipeDto RequiredRecipe(string id) => recipes.Find(x => x.Id == id) ?? throw Missing("Рецепт не найден.");

    private RecipeDto Snapshot(RecipeDto recipe) => recipe with
    {
        IsSaved = collection.Contains(recipe.Id),
        Ingredients = recipe.Ingredients.Select(x => x with { AtHome = foods[x.FoodId].Present }).ToArray(),
        Steps = [..recipe.Steps],
    };

    private FoodDto FindOrCreateFood(string name)
    {
        var key = Key(name);
        if (key == "помидор")
            return foods["tomato"];
        var found = foods.Values.FirstOrDefault(x => Key(x.Name) == key);
        if (found is not null)
            return found;
        var food = new FoodDto(Guid.NewGuid().ToString("N"), name.Trim(), "Другие продукты", false);
        foods.Add(food.Id, food);
        return food;
    }

    private void QueuePurchase(FoodDto food, string amount, bool replaceAmount)
    {
        if (!shopping.TryGetValue(food.Id, out var current) || current.Purchased || replaceAmount)
            shopping[food.Id] = new ShoppingDto(food.Id, food.Name, amount, false);
    }

    private static string Key(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant().Replace('ё', 'е');

    private static HttpRequestException Missing(string message) => new(message, null, HttpStatusCode.NotFound);
}
