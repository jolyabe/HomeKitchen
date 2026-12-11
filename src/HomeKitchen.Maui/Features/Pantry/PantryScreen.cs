using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Pantry;

internal sealed class PantryScreen(ScreenContext view)
{
    internal async Task Show()
    {
        var foods = await view.Api.Foods();
        view.Body.Add(Headline("Ингредиенты дома"));
        var items = Stack(1);
        foreach (var food in foods.Where(x => x.Present))
        {
            var foodRow = Pair(Stack(3, Copy(food.Name, 15, bold: true), Copy(food.Category, 12, Muted)), Copy("•", 15, Cherry));
            var card = Card(foodRow, radius: 0, padding: 12);
            Tappable(card, food.Name, () => view.ShowSheet(food.Name, sheet =>
                sheet.Add(ButtonFor("Убрать из ингредиентов дома", () => view.Write(view.HideSheet,
                    () => view.Api.SetPantry(food.Id, false), view.Refresh), outlined: true))));
            items.Add(card);
        }
        view.Body.Add(items.Children.Count == 0 ? Empty("Добавьте продукты, которые есть дома.") : items);
        view.Body.Add(ButtonFor("Добавить продукт", () => view.ShowSheet("Добавить продукт", sheet => AddFoodPanel(sheet, foods))));
    }

    private void AddFoodPanel(VerticalStackLayout sheet, FoodDto[] foods)
    {
        FoodDto? selected = null;
        var input = Field("Найти продукт");
        var results = Stack(6);
        var scroll = new ScrollView { Content = results, HeightRequest = 240 };
        var add = ButtonFor("Добавить", async () =>
        {
            if (selected is not null)
                await view.Write(view.HideSheet, () => view.Api.SetPantry(selected.Id, true), view.Refresh);
        });
        add.IsEnabled = false;
        sheet.Add(Card(input, padding: new Thickness(12, 0), outline: true));
        sheet.Add(scroll);
        sheet.Add(add);
        input.TextChanged += (_, _) => FillFoods();
        FillFoods();

        void FillFoods()
        {
            results.Clear();
            var known = foods.Where(x => !x.Present && x.Name.Contains(input.Text?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (selected is not null && !known.Any(x => x.Id == selected.Id))
            {
                selected = null;
                add.IsEnabled = false;
            }
            if (known.Length == 0)
                results.Add(Empty("Продукт не найден."));
            foreach (var food in known)
            {
                var check = Check(selected?.Id == food.Id);
                var row = CheckRow(food.Name, food.Category, check);
                check.CheckedChanged += (_, e) =>
                {
                    if (e.Value && selected?.Id != food.Id)
                    {
                        selected = food;
                        add.IsEnabled = true;
                        FillFoods();
                    }
                    else if (!e.Value && selected?.Id == food.Id)
                    {
                        selected = null;
                        add.IsEnabled = false;
                    }
                };
                results.Add(row);
            }
        }
    }
}
