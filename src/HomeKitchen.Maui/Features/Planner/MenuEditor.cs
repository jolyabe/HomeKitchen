using HomeKitchen.Contracts;
using static HomeKitchen.Maui.Features.Planner.KitchenCalendar;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Planner;

internal sealed class MenuEditor(ScreenContext view)
{
    internal Task Show(RecipeDto recipe) => view.ShowSheet("Добавить в меню", sheet =>
    {
        var datePicker = DateField(view.Week.AddDays(2));
        var picker = new Picker { ItemsSource = MealLabels, Title = "Выберите приём пищи", FontFamily = "Golos", TextColor = Ink, TitleColor = Muted };
        sheet.Add(Copy("ДЕНЬ", 12, Muted, bold: true));
        sheet.Add(Card(datePicker, padding: new Thickness(12, 0), outline: true));
        sheet.Add(Copy("ПРИЁМ ПИЩИ", 12, Muted, bold: true));
        sheet.Add(Card(picker, padding: new Thickness(12, 0), outline: true));
        var add = ButtonFor("Добавить", async () =>
        {
            if (datePicker.Date is DateTime date && picker.SelectedIndex >= 0)
            {
                view.HideSheet();
                await Confirm(recipe, DateOnly.FromDateTime(date), MealKeys[picker.SelectedIndex]);
            }
        });
        add.IsEnabled = false;
        picker.SelectedIndexChanged += (_, _) => add.IsEnabled = picker.SelectedIndex >= 0;
        sheet.Add(add);
    });
    internal Task Confirm(RecipeDto recipe, DateOnly date, string meal)
    {
        var saved = false;
        return view.Write(null, async () =>
        {
            var existing = (await view.Api.Menu(StartOfWeek(date))).FirstOrDefault(x => x.Date == date && x.Meal == meal);
            if (existing is not null && existing.RecipeId != recipe.Id &&
                !await view.Confirm("Заменить блюдо?", existing.RecipeTitle, "Заменить"))
                return;
            await view.Api.SetMenu(date, meal, recipe.Id, existing?.RecipeId);
            saved = true;
        }, () => saved ? ShowSaved(recipe, date) : Task.CompletedTask);
    }

    private Task ShowSaved(RecipeDto recipe, DateOnly date)
    {
        view.HideSheet();
        return view.ShowSheet("Добавлено в меню", sheet =>
        {
            sheet.Add(Copy(recipe.Title, 15, bold: true));
            sheet.Add(ButtonFor("Открыть меню дня", () => view.OpenPlannedDay(date)));
        });
    }
}
