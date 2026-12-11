using System.Globalization;
using HomeKitchen.Contracts;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Planner;

internal static class KitchenCalendar
{
    internal static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    internal static readonly string[] MealKeys = [Meals.Breakfast, Meals.Lunch, Meals.Dinner];
    internal static readonly string[] MealLabels = ["Завтрак", "Обед", "Ужин"];

    internal static DateOnly StartOfWeek(DateOnly date) => date.AddDays(-((int)date.DayOfWeek + 6) % 7);

    internal static DatePicker DateField(DateOnly date) => new()
    {
        Date = date.ToDateTime(TimeOnly.MinValue), Format = "dd.MM.yyyy", FontFamily = "Golos",
        TextColor = Ink, MinimumHeightRequest = 48,
    };

    internal static string UpperFirst(string text) => char.ToUpper(text[0], Russian) + text[1..];
}
