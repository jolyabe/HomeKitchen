using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Book;

internal sealed class BookScreens(ScreenContext view)
{
    internal async Task Book()
    {
        var saved = await view.Api.Collection();
        var own = await view.Api.Recipes(own: true);
        view.Body.Add(Headline("Книга рецептов"));
        view.Body.Add(Section("Коллекции"));
        var row = Columns(50, GridLength.Star, 16);
        row.ColumnSpacing = 12;
        var mark = Card(Icon("bookmark_outline.png", 20), Rose);
        mark.HeightRequest = 50;
        row.Add(mark, 0);
        var text = Stack(3, Copy("Быстрые ужины", 18, bold: true),
            Copy(saved.Length == 0 ? "Пока пусто" : $"Рецептов: {saved.Length}", 12, Muted));
        text.VerticalOptions = LayoutOptions.Center;
        row.Add(text, 1);
        row.Add(Icon("chevron_icon.png", 16), 2);
        var collection = Card(row, padding: 14, outline: true);
        Tappable(collection, "Быстрые ужины", () => view.Go(new Route(Screen.Collection)));
        view.Body.Add(collection);
        view.Body.Add(ButtonFor("Создать рецепт", () => view.Go(new Route(Screen.Editor))));
        if (own.Length == 0)
            return;
        view.Body.Add(Section("Мои рецепты"));
        foreach (var recipe in own)
            view.Body.Add(view.RecipeRow(recipe));
    }

    internal async Task Collection()
    {
        var saved = await view.Api.Collection();
        view.Body.Add(Headline("Быстрые ужины", 28));
        if (saved.Length != 0)
        {
            foreach (var recipe in saved)
                view.Body.Add(view.RecipeRow(recipe));
            return;
        }

        var mark = Card(Icon("bookmark_outline.png", 25), Rose, radius: 8, padding: 22);
        mark.HorizontalOptions = LayoutOptions.Center;
        var title = Copy("Здесь пока пусто", 20, bold: true);
        title.HorizontalTextAlignment = TextAlignment.Center;
        var subtitle = Copy("Сохраните рецепт, который хотите приготовить снова.", 14, Muted);
        subtitle.HorizontalTextAlignment = TextAlignment.Center;
        view.Body.Add(Card(Stack(14, mark, title, subtitle, ButtonFor("Найти рецепт", () => view.Tab(Screen.Recipes))),
            padding: 20, outline: true));
    }
}
