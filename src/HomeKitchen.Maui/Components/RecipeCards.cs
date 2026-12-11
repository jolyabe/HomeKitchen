using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui;

internal sealed class RecipeCards(IKitchenData api)
{
    internal ImageSource? ImageSourceFor(string? image) => image switch
    {
        null => null,
        { } path when path.StartsWith("/api/photos/", StringComparison.Ordinal) => StoredPhoto(path),
        { } path when path.StartsWith("dish_", StringComparison.Ordinal) => ImageSource.FromFile(System.IO.Path.ChangeExtension(path, ".jpg")),
        _ => ImageSource.FromFile(image),
    };

    private ImageSource? StoredPhoto(string path)
    {
        var photo = api.Photo(path);
        if (photo.Uri is not null)
            return ImageSource.FromUri(photo.Uri);
        return photo.Bytes is { } bytes
            ? ImageSource.FromStream(() => new MemoryStream(bytes, writable: false))
            : null;
    }

    internal View Artwork(string? image, double height, double width = -1)
    {
        var source = ImageSourceFor(image);
        var frame = Card(source is null
            ? Icon("tab_recipes.png", 24)
            : new Image { Source = source, Aspect = Aspect.AspectFill },
            source is null ? Rose : Colors.White, radius: 5);
        frame.HeightRequest = height;
        frame.WidthRequest = width;
        return frame;
    }

    internal View Row(RecipeDto recipe, bool showStock, Func<Task> action)
    {
        var row = Columns(62, GridLength.Star, 16);
        row.MinimumHeightRequest = 80;
        row.ColumnSpacing = 12;
        row.Padding = 9;
        row.Add(Artwork(recipe.Image, 60, 62), 0);
        var text = Stack(3, Copy(recipe.Title, 14, bold: true),
            Copy($"{recipe.Minutes} мин · {Portions(recipe.Servings)}", 11, Muted, bold: true));
        text.VerticalOptions = LayoutOptions.Center;
        if (showStock)
        {
            var missing = recipe.Ingredients.Where(x => !x.AtHome).Select(x => x.Name.ToLowerInvariant()).Distinct().ToArray();
            text.Add(Copy(missing.Length == 0 ? "Всё есть дома" : $"Не хватает: {JoinIngredients(missing)}",
                11, missing.Length == 0 ? Cherry : GoldText, bold: true));
        }
        row.Add(text, 1);
        row.Add(Icon("chevron_icon.png", 16), 2);
        var card = Stack(0, row, new BoxView { HeightRequest = 1, Color = Line });
        card.BackgroundColor = Colors.White;
        Tappable(card, recipe.Title, action);
        return card;
    }

    private static string JoinIngredients(string[] names) =>
        names.Length < 2 ? string.Join("", names) : $"{string.Join(", ", names[..^1])} и {names[^1]}";

    internal static string Portions(int count) =>
        $"{count} {(count % 100 is >= 11 and <= 14 ? "порций" : (count % 10) switch { 1 => "порция", >= 2 and <= 4 => "порции", _ => "порций" })}";
}
