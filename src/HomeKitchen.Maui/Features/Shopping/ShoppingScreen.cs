using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Shopping;

internal sealed class ShoppingScreen(ScreenContext view)
{
    internal async Task Show()
    {
        var items = await view.Api.Shopping();
        view.Body.Add(Headline("Список покупок"));
        view.Body.Add(ButtonFor("Добавить покупку", () => view.ShowSheet("Добавить покупку", NewShoppingPanel)));
        AddShoppingGroup("Нужно купить", "Пока нечего покупать", items.Where(x => !x.Purchased));
        AddShoppingGroup("Куплено", "Пока ничего не отмечено", items.Where(x => x.Purchased));
    }

    private void NewShoppingPanel(VerticalStackLayout sheet)
    {
        var name = Field("Название продукта");
        var amount = Field("Количество");
        sheet.Add(Card(name, padding: new Thickness(12, 0), outline: true));
        sheet.Add(Card(amount, padding: new Thickness(12, 0), outline: true));
        sheet.Add(ButtonFor("Добавить", () => view.Write(view.HideSheet, () => view.Api.AddShopping(name.Text ?? "", amount.Text ?? ""), view.Refresh)));
    }

    private void AddShoppingGroup(string title, string empty, IEnumerable<ShoppingDto> items)
    {
        view.Body.Add(Section(title));
        var list = Stack(1);
        foreach (var item in items)
        {
            var check = Check(item.Purchased);
            var row = CheckRow(item.Name, item.Amount, check);
            check.CheckedChanged += async (_, e) =>
            {
                if (e.Value == item.Purchased)
                    return;
                await view.Write(null, () => view.Api.SetPurchased(item.Id, e.Value), view.Refresh);
                if (view.IsCurrent)
                    check.IsChecked = item.Purchased;
            };
            list.Add(row);
        }
        view.Body.Add(list.Children.Count == 0 ? Empty(empty) : list);
    }
}
