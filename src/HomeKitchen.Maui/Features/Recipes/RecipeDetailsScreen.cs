using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using HomeKitchen.Maui.Features.Planner;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Recipes;

internal sealed class RecipeDetailsScreen(ScreenContext view)
{
    internal async Task Show()
    {
        var recipe = await view.Api.Recipe(view.Route.Id!);
        view.Header("Рецепт", IconButton(recipe.IsSaved ? "bookmark_filled.png" : "bookmark_outline.png",
            recipe.IsSaved ? "В коллекции" : "Сохранить в коллекцию", () => SavePanel(recipe)));
        view.Body.Spacing = 9;
        view.Body.Add(view.Cards.Artwork(recipe.Image, 152));
        view.Body.Add(Headline(recipe.Title, 28));
        view.Body.Add(Copy($"◷  {recipe.Minutes} мин     ·    {RecipeCards.Portions(recipe.Servings)}", 12, Muted, bold: true));
        view.Body.Add(Section("Ингредиенты"));
        var ingredients = Stack(0);
        foreach (var ingredient in recipe.Ingredients)
        {
            var row = Columns(GridLength.Star, GridLength.Auto, GridLength.Auto);
            row.Padding = new Thickness(12, 8);
            row.ColumnSpacing = 10;
            row.Add(Copy(ingredient.Name, 14, bold: true), 0);
            row.Add(Copy(ingredient.Amount, 12, Muted), 1);
            var badge = Pill(ingredient.AtHome ? "✓ Есть дома" : "+ Докупить", !ingredient.AtHome);
            row.Add(badge, 2);
            if (!ingredient.AtHome)
                Tappable(badge, $"Докупить {ingredient.Name}", () => ShoppingPanel(recipe, ingredient));
            ingredients.Add(row);
            ingredients.Add(new BoxView { Color = Line, HeightRequest = 1 });
        }
        view.Body.Add(Card(ingredients));
        view.Body.Add(Section("Как приготовить"));
        view.Body.Add(Copy(recipe.Summary, 14, Muted));
        if (recipe.IsOwn)
            view.Body.Add(ButtonFor("Редактировать рецепт", () => view.Go(new Route(Screen.Editor, recipe.Id, Draft: recipe)), outlined: true));
        var missing = recipe.Ingredients.Any(x => !x.AtHome);
        view.Footer(ButtonFor(missing ? "Посмотреть шаги" : "Начать готовить",
                () => view.Go(new Route(Screen.Cooking, recipe.Id, Draft: recipe)), soft: missing),
            Pair(ButtonFor("Добавить в меню", () => new MenuEditor(view).Show(recipe), soft: true),
                ButtonFor("В список покупок", () => ShoppingPanel(recipe), outlined: !missing), equal: true));
    }

    private Task SavePanel(RecipeDto recipe) => view.ShowSheet("Сохранить в коллекцию", sheet =>
    {
        var label = recipe.IsSaved ? "Убрать из «Быстрых ужинов»" : "Быстрые ужины";
        sheet.Add(ButtonFor(label, () => view.Write(view.HideSheet, () => view.Api.SaveToCollection(recipe.Id, !recipe.IsSaved), view.Refresh),
            outlined: true));
    });

    private Task ShoppingPanel(RecipeDto recipe, IngredientDto? one = null) => view.ShowSheet("В список покупок", sheet =>
    {
        var missing = one is null ? recipe.Ingredients.Where(x => !x.AtHome).ToArray() : [one];
        if (missing.Length == 0)
        {
            sheet.Add(Empty("Все ингредиенты уже есть дома."));
            return;
        }
        sheet.Add(Copy("Из этого рецепта нужно докупить:", 14, Muted));
        var items = Stack(7);
        foreach (var item in missing)
            items.Add(Card(Copy($"{item.Name} · {item.Amount}", 14, GoldText, bold: true), Gold, padding: 14));
        sheet.Add(missing.Length > 4 ? new ScrollView { Content = items, HeightRequest = 230 } : items);
        var add = ButtonFor("Добавить", () => view.Write(view.HideSheet,
            () => one is null ? view.Api.AddRecipeShopping(recipe.Id) : view.Api.AddShopping(one.Name, one.Amount),
            () => view.ShowSheet("Добавлено в покупки", done =>
            {
                done.Add(ButtonFor("Открыть покупки", () => view.Go(new Route(Screen.Shopping))));
            })));
        sheet.Add(add);
    });
}
