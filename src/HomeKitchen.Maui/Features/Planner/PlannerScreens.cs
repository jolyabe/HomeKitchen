using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.Features.Planner.KitchenCalendar;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Planner;

internal sealed class PlannerScreens(ScreenContext view)
{
    internal async Task Week()
    {
        var entries = await view.Api.Menu(view.Week);
        view.Body.Add(Headline("Меню на неделю"));
        var end = view.Week.AddDays(6);
        view.Body.Add(ButtonFor(view.Week.Month == end.Month
                ? $"{view.Week.Day}–{end.ToString("d MMMM", Russian)}   ▦"
                : $"{view.Week.ToString("d MMM", Russian)} – {end.ToString("d MMM", Russian)}   ▦",
            () => view.ShowSheet("Выбрать неделю", WeekPanel), soft: true, height: 38));

        var table = Stack(1);
        var header = Columns(52, GridLength.Star, GridLength.Star, GridLength.Star);
        header.Padding = 9;
        header.BackgroundColor = Pale;
        header.Add(Copy("День", 11, bold: true), 0);
        for (var i = 0; i < MealLabels.Length; i++)
            header.Add(Copy(MealLabels[i], 11, bold: true), i + 1);
        table.Add(header);
        for (var offset = 0; offset < 7; offset++)
        {
            var date = view.Week.AddDays(offset);
            var row = Columns(52, GridLength.Star, GridLength.Star, GridLength.Star);
            row.BackgroundColor = Colors.White;
            row.MinimumHeightRequest = 68;
            row.Padding = new Thickness(9, 6);
            row.ColumnSpacing = 6;
            var day = Stack(3, Copy(UpperFirst(date.ToString("ddd", Russian)), 11, Muted), Copy($"{date.Day}   ›", 16, Cherry, bold: true));
            day.VerticalOptions = LayoutOptions.Center;
            row.Add(day, 0);
            for (var i = 0; i < MealKeys.Length; i++)
            {
                var selected = entries.FirstOrDefault(x => x.Date == date && x.Meal == MealKeys[i]);
                row.Add(Copy(selected?.RecipeTitle ?? "Не выбрано", 11, selected is null ? Muted : Ink), i + 1);
            }
            Tappable(row, UpperFirst(date.ToString("dddd, d MMMM", Russian)), () => view.Go(new Route(Screen.Day, Date: date)));
            table.Add(row);
        }
        view.Body.Add(table);
    }

    private void WeekPanel(VerticalStackLayout sheet)
    {
        var datePicker = DateField(view.Week);
        sheet.Add(datePicker);
        sheet.Add(ButtonFor("Показать неделю", async () =>
        {
            if (datePicker.Date is DateTime date)
                view.Week = StartOfWeek(DateOnly.FromDateTime(date));
            view.HideSheet();
            await view.Refresh();
        }));
    }

    internal async Task Day()
    {
        var date = view.Route.Date!.Value;
        var entries = (await view.Api.Menu(StartOfWeek(date))).Where(x => x.Date == date).ToArray();
        RecipeDto[] recipes = entries.Length == 0 ? [] : await view.Api.Recipes();
        view.Body.Add(Headline(UpperFirst(date.ToString("dddd, d MMMM", Russian)), 28));
        for (var i = 0; i < MealKeys.Length; i++)
        {
            var meal = MealKeys[i];
            view.Body.Add(Section(MealLabels[i]));
            var slot = entries.FirstOrDefault(x => x.Meal == meal);
            var recipe = slot is null ? null : recipes.FirstOrDefault(x => x.Id == slot.RecipeId);
            if (recipe is not null)
                view.Body.Add(view.RecipeRow(recipe));
            else
                view.Body.Add(ButtonFor("+   Выбрать блюдо", () => view.Go(new Route(Screen.Recipes, Date: date, Meal: meal)), outlined: true, height: 61));
        }
    }
}
