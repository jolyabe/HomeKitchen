using Microsoft.Maui.Controls.Shapes;

namespace HomeKitchen.Maui;

internal static class KitchenUi
{
    internal static readonly Color Canvas = Color.FromArgb("#F1EFF3");
    internal static readonly Color Ink = Color.FromArgb("#25212D");
    internal static readonly Color Muted = Color.FromArgb("#625967");
    internal static readonly Color Cherry = Color.FromArgb("#782C42");
    internal static readonly Color CherryDark = Color.FromArgb("#522239");
    internal static readonly Color Line = Color.FromArgb("#DCD6DF");
    internal static readonly Color Rose = Color.FromArgb("#EBE0E7");
    internal static readonly Color Pale = Color.FromArgb("#E7E2EA");
    internal static readonly Color Gold = Color.FromArgb("#F4E4B0");
    internal static readonly Color GoldText = Color.FromArgb("#774906");

    internal static VerticalStackLayout Stack(double spacing, params View[] children)
    {
        var layout = new VerticalStackLayout { Spacing = spacing };
        foreach (var child in children)
            layout.Add(child);
        return layout;
    }

    internal static Grid Columns(params GridLength[] columns)
    {
        var grid = new Grid();
        foreach (var width in columns)
            grid.ColumnDefinitions.Add(new ColumnDefinition(width));
        return grid;
    }

    internal static Grid Pair(View left, View right, bool equal = false)
    {
        var grid = Columns(GridLength.Star, equal ? GridLength.Star : GridLength.Auto);
        grid.ColumnSpacing = 8;
        grid.Add(left, 0);
        grid.Add(right, 1);
        return grid;
    }

    internal static Label Copy(string text, double size = 14, Color? color = null, bool bold = false) => new()
    {
        Text = text, FontSize = size, TextColor = color ?? Ink, FontFamily = "Golos",
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        VerticalTextAlignment = TextAlignment.Center,
    };

    internal static Label Headline(string title, double size = 30)
    {
        var label = Copy(title, size, bold: true);
        label.FontFamily = DeviceInfo.Platform == DevicePlatform.Android ? "serif" : "Georgia";
        return label;
    }

    internal static Label Section(string title) => Copy(title, 17, bold: true);

    internal static Border Card(View content, Color? background = null, double radius = 5, Thickness padding = default, bool outline = false) =>
        new()
        {
            Content = content, Padding = padding, BackgroundColor = background ?? Colors.White,
            Stroke = outline ? Line : Colors.Transparent, StrokeThickness = outline ? 1 : 0,
            StrokeShape = new RoundRectangle { CornerRadius = radius },
        };

    internal static Image Icon(string file, double size) => new()
    {
        Source = file, WidthRequest = size, HeightRequest = size,
        Aspect = Aspect.AspectFit, VerticalOptions = LayoutOptions.Center,
    };

    internal static void Tappable(View view, string description, Func<Task> action)
    {
        SemanticProperties.SetDescription(view, description);
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await action();
        view.GestureRecognizers.Add(tap);
    }

    internal static Button ButtonFor(string text, Func<Task> action, bool outlined = false, bool soft = false,
        int height = 48, int width = -1)
    {
        var button = new Button
        {
            Text = text, FontFamily = "Golos", FontSize = 14, FontAttributes = FontAttributes.Bold,
            BackgroundColor = outlined ? Colors.White : soft ? Rose : Cherry,
            TextColor = outlined || soft ? CherryDark : Colors.White,
            BorderWidth = outlined ? 1 : 0, BorderColor = Line, CornerRadius = 5,
            HeightRequest = height, WidthRequest = width,
            Padding = new Thickness(12, 0), TextTransform = TextTransform.None,
        };
        button.Clicked += async (_, _) => await action();
        return button;
    }

    internal static View IconButton(string file, string description, Func<Task> action)
    {
        var icon = Icon(file, 20);
        icon.HorizontalOptions = LayoutOptions.Center;
        var button = Card(icon);
        button.WidthRequest = 44;
        button.HeightRequest = 44;
        Tappable(button, description, action);
        return button;
    }

    internal static View Empty(string text) => Card(Copy(text, 13, Muted), Pale, padding: 18);

    internal static View Pill(string text, bool missing = false)
    {
        var label = Copy(text, 11, missing ? GoldText : CherryDark, bold: true);
        return Card(label, missing ? Gold : Rose, padding: new Thickness(7, 5));
    }

    internal static Entry Field(string placeholder, string? value = null, bool numeric = false) => new()
    {
        Placeholder = placeholder, Text = value, FontFamily = "Golos", FontSize = 14,
        TextColor = Ink, PlaceholderColor = Muted, BackgroundColor = Colors.White,
        MinimumHeightRequest = 48, Keyboard = numeric ? Keyboard.Numeric : Keyboard.Default,
    };

    internal static Editor TextArea(string placeholder, string? value = null) => new()
    {
        Placeholder = placeholder, Text = value, FontFamily = "Golos", FontSize = 14,
        TextColor = Ink, PlaceholderColor = Muted, BackgroundColor = Colors.White,
        MinimumHeightRequest = 56, AutoSize = EditorAutoSizeOption.TextChanges,
    };

    internal static CheckBox Check(bool value)
    {
        var check = new CheckBox { IsChecked = value, Color = Cherry, VerticalOptions = LayoutOptions.Center };
#if ANDROID
        check.HandlerChanged += (_, _) =>
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26) && check.Handler?.PlatformView is Android.Views.View native)
                native.ImportantForAutofill = Android.Views.ImportantForAutofill.No;
        };
#endif
        return check;
    }

    internal static View CheckRow(string title, string detail, CheckBox check)
    {
        var info = Stack(2, Copy(title, 14, bold: true));
        if (!string.IsNullOrEmpty(detail))
            info.Add(Copy(detail, 12, Muted));
        info.VerticalOptions = LayoutOptions.Center;
        Tappable(info, title, () => { check.IsChecked = !check.IsChecked; return Task.CompletedTask; });
        return Card(Pair(info, check), padding: new Thickness(12, 2), outline: true);
    }
}
