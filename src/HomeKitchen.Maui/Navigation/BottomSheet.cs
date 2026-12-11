using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui;

internal sealed class BottomSheet(Grid host, Func<bool> canClose)
{
    private Grid? overlay;
    internal bool IsOpen => overlay is not null;

    internal async Task Show(string title, Action<VerticalStackLayout> fill)
    {
        if (IsOpen)
            return;

        var shade = new BoxView { Color = Color.FromArgb("#64515C71") };
        Tappable(shade, "Закрыть панель", Close);
        var content = Stack(12);
        content.Padding = new Thickness(20, 10, 20, 22);
        content.Add(new BoxView
        {
            Color = Muted, WidthRequest = 34, HeightRequest = 3,
            HorizontalOptions = LayoutOptions.Center, CornerRadius = 2,
        });
        content.Add(Pair(Copy(title, 20, bold: true), ButtonFor("×", Close, soft: true, height: 44, width: 44)));
        fill(content);

        var panel = Card(content, Colors.White, radius: 14);
        panel.VerticalOptions = LayoutOptions.End;
        panel.TranslationY = 480;
        overlay = new Grid { Children = { shade, panel } };
        host.Add(overlay);
        await panel.TranslateToAsync(0, 0, 220, Easing.CubicOut);
    }

    internal void Hide()
    {
        if (overlay is not null)
            host.Children.Remove(overlay);
        overlay = null;
    }

    private Task Close()
    {
        if (canClose())
            Hide();
        return Task.CompletedTask;
    }
}
