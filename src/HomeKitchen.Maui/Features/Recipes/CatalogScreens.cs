using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using HomeKitchen.Maui.Features.Planner;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Recipes;

internal sealed class CatalogScreens(ScreenContext view)
{
    internal async Task Recipes()
    {
        var all = await view.Api.Recipes();
        view.Body.Spacing = 11;
        view.Body.Add(Headline(view.Route.IsPickingMenu ? "Выбрать блюдо" : "Рецепты"));
        var search = Columns(20, GridLength.Star);
        search.ColumnSpacing = 10;
        search.Add(Icon("search_icon.png", 19), 0);
        search.Add(Copy("Найти рецепт", 14, Muted, bold: true), 1);
        var searchCard = Card(search, padding: new Thickness(16, 0), outline: true);
        searchCard.HeightRequest = 50;
        Tappable(searchCard, "Найти рецепт", () => OpenSearch());
        view.Body.Add(searchCard);
        if (!view.Route.IsPickingMenu)
            view.Body.Add(ButtonFor("Из продуктов дома   ›", () => view.Go(new Route(Screen.Match))));
        view.Body.Add(Pair(Section("На ужин"),
            ButtonFor("До 20 минут", () => OpenSearch(quick: true), outlined: true, height: 44)));
        var list = Stack(0);
        foreach (var recipe in all)
            list.Add(view.RecipeRow(recipe, action: () => SelectRecipe(recipe)));
        view.Body.Add(list);
    }

    private Task OpenSearch(bool quick = false) => view.Go(new Route(Screen.Search, Date: view.Route.Date,
        Meal: view.Route.Meal, Search: new SearchOptions { Quick = quick }));

    private Task SelectRecipe(RecipeDto recipe) => view.Route.IsPickingMenu
        ? new MenuEditor(view).Confirm(recipe, view.Route.Date!.Value, view.Route.Meal!)
        : view.OpenRecipe(recipe.Id);

    internal async Task Search()
    {
        var options = view.Route.Search ?? new SearchOptions();
        var loader = view.Retain(new RecipeSearch((text, fast, token) => view.Api.Recipes(text, fast, token: token)));
        var results = Stack(9);
        var query = Field("Название рецепта", options.Query);
        var field = Columns(19, GridLength.Star);
        field.ColumnSpacing = 10;
        field.Add(Icon("search_icon.png", 19), 0);
        field.Add(query, 1);
        var filter = ButtonFor("Фильтры", () => view.ShowSheet("Фильтры", sheet => FilterPanel(sheet, options)),
            outlined: true, height: 50);
        filter.ImageSource = "filters_icon.png";
        filter.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left, 5);
        view.Body.Add(Pair(Card(field, padding: new Thickness(14, 0), outline: true), filter));
        var suggestion = new HorizontalStackLayout { Spacing = 8 };
        suggestion.Add(Copy("Попробуйте", 12, Muted, bold: true));
        suggestion.Add(ButtonFor("тосты", () =>
        {
            query.Text = "тосты";
            query.Unfocus();
            return Task.CompletedTask;
        }, outlined: true, height: 44));
        if (options.Quick)
            suggestion.Add(Pill("До 20 минут"));
        view.Body.Add(suggestion);
        view.Body.Add(Section("Результаты"));
        view.Body.Add(results);

        query.TextChanged += async (_, change) =>
        {
            options.Query = change.NewTextValue ?? "";
            try
            {
                Fill(await loader.Fetch(options.Query, options.Quick, TimeSpan.FromMilliseconds(180)));
            }
            catch (Exception ex) when (UiErrors.IsExpected(ex))
            {
                if (view.IsCurrent)
                {
                    results.Clear();
                    results.Add(Empty(UiErrors.Message(ex)));
                }
            }
        };
        Fill(await loader.Fetch(options.Query, options.Quick));

        void Fill(RecipeDto[]? recipes)
        {
            if (recipes is null || !view.IsCurrent)
                return;
            results.Clear();
            if (recipes.Length == 0)
                results.Add(Empty("По вашему запросу ничего не найдено."));
            foreach (var recipe in recipes)
                results.Add(view.RecipeRow(recipe, showStock: true, action: () => SelectRecipe(recipe)));
        }
    }

    private void FilterPanel(VerticalStackLayout sheet, SearchOptions options)
    {
        var check = Check(options.Quick);
        sheet.Add(CheckRow("До 20 минут", "Время приготовления", check));
        sheet.Add(Pair(ButtonFor("Сбросить", () => { check.IsChecked = false; return Task.CompletedTask; }, outlined: true),
            ButtonFor("Применить", async () =>
            {
                options.Quick = check.IsChecked;
                view.HideSheet();
                await view.Refresh();
            }), equal: true));
    }

    internal async Task Match()
    {
        var recipes = await view.Api.Recipes();
        var foods = await view.Api.Foods();
        view.Body.Add(Section("Ваши продукты"));
        var chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var food in foods.Where(x => x.Present))
        {
            var chip = Pill(food.Name);
            chip.Margin = new Thickness(0, 0, 8, 8);
            chips.Add(chip);
        }
        if (chips.Children.Count == 0)
            chips.Add(Copy("Список пуст", 13, Muted));
        view.Body.Add(chips);
        view.Body.Add(ButtonFor("Изменить продукты", () => view.Go(new Route(Screen.Pantry)), outlined: true));
        AddGroup("Можно приготовить сейчас", recipes.Where(x => x.Ingredients.All(i => i.AtHome)).ToArray());
        AddGroup("Нужно докупить", recipes.Where(x => x.Ingredients.Any(i => !i.AtHome))
            .OrderBy(x => x.Ingredients.Count(i => !i.AtHome)).ToArray());
    }

    private void AddGroup(string title, RecipeDto[] recipes)
    {
        view.Body.Add(Section(title));
        if (recipes.Length == 0)
            view.Body.Add(Empty("В этой группе пока нет рецептов."));
        foreach (var recipe in recipes)
            view.Body.Add(view.RecipeRow(recipe, showStock: true));
    }
}
