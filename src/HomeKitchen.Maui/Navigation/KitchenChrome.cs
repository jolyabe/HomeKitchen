using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui;

internal sealed class KitchenChrome
{
    private readonly Func<Task> back;
    private View? header;
    private View? footer;

    internal KitchenChrome(Func<Task> back)
    {
        this.back = back;
        Body.Padding = new Thickness(20, 12, 20, 14);
        Root.Add(new ScrollView { Content = Body, VerticalScrollBarVisibility = ScrollBarVisibility.Never }, 0, 1);
    }

    internal VerticalStackLayout Body { get; } = Stack(12);

    internal Grid Root { get; } = new()
    {
        RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
    };

    internal void Header(string title, View? action = null)
    {
        var grid = Columns(44, GridLength.Star, GridLength.Auto);
        grid.Padding = new Thickness(20, 3, 20, 4);
        grid.HeightRequest = 51;
        grid.ColumnSpacing = 12;
        grid.Add(IconButton("nav_back.png", "Назад", back), 0);
        grid.Add(Copy(title, 16, bold: true), 1);
        if (action is not null)
            grid.Add(action, 2);
        if (header is not null)
            Root.Children.Remove(header);
        header = grid;
        Root.Add(header, 0, 0);
    }

    internal void Footer(params View[] children)
    {
        if (footer is not null)
            Root.Children.Remove(footer);
        var controls = Stack(8, children);
        controls.Padding = new Thickness(20, 6, 20, 10);
        footer = controls;
        Root.Add(footer, 0, 2);
    }

    internal void AddTabs(Screen active, Func<Screen, Task> navigate)
    {
        (Screen Screen, string Title, string Icon)[] items =
        [
            (Screen.Recipes, "Рецепты", "tab_recipes.png"),
            (Screen.Pantry, "Ингредиенты", "tab_pantry.png"),
            (Screen.Week, "Меню", "tab_menu.png"),
            (Screen.Shopping, "Покупки", "tab_shop.png"),
            (Screen.Book, "Книга", "tab_book.png"),
        ];
        var tabs = Columns(items.Select(_ => GridLength.Star).ToArray());
        tabs.BackgroundColor = Colors.White;
        tabs.HeightRequest = 56;
        tabs.Padding = new Thickness(5, 0);
        for (var i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var icon = Icon(item.Icon, 19);
            icon.HorizontalOptions = LayoutOptions.Center;
            var label = Copy(item.Title, 10, active == item.Screen ? Cherry : Muted, bold: true);
            label.HorizontalTextAlignment = TextAlignment.Center;
            var detail = Stack(3, icon, label);
            detail.VerticalOptions = LayoutOptions.Center;
            var column = new Grid { HeightRequest = 56, Children = { detail } };
            Tappable(column, item.Title, () => navigate(item.Screen));
            tabs.Add(column, i);
        }
        Root.Add(Stack(0, new BoxView { HeightRequest = 1, Color = Line }, tabs), 0, 3);
    }
}
