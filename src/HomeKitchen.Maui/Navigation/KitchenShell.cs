using HomeKitchen.Maui.Features.Book;
using HomeKitchen.Maui.Features.Pantry;
using HomeKitchen.Maui.Features.Planner;
using HomeKitchen.Maui.Features.Recipes;
using HomeKitchen.Maui.Features.Shopping;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui;

internal sealed class KitchenShell : ContentPage
{
    private readonly KitchenNavigation navigation = new();
    private readonly Grid host = new();
    private readonly IKitchenData api;
    private readonly BottomSheet sheet;
    private ScreenContext? active;
    private bool writing;

    internal KitchenShell(IKitchenData api)
    {
        this.api = api;
        sheet = new BottomSheet(host, () => !writing);
        BackgroundColor = Canvas;
        SafeAreaEdges = global::Microsoft.Maui.SafeAreaEdges.All;
        Content = host;
    }

    internal DateOnly Week { get; set; } = KitchenCalendar.StartOfWeek(DateOnly.FromDateTime(DateTime.Today));

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (active is null)
            await Render();
    }

    protected override bool OnBackButtonPressed()
    {
        if (writing)
            return true;
        if (!sheet.IsOpen && navigation.Previous is null)
            return base.OnBackButtonPressed();
        _ = Back();
        return true;
    }

    internal bool IsCurrent(ScreenContext context) => ReferenceEquals(active, context);

    internal Task Go(ScreenContext source, Route destination, bool root = false) =>
        IsCurrent(source) ? Open(destination, root) : Task.CompletedTask;

    internal Task Tab(ScreenContext source, Screen destination) =>
        IsCurrent(source) ? SwitchTab(destination) : Task.CompletedTask;

    internal Task OpenPlannedDay(ScreenContext source, DateOnly date)
    {
        if (writing || !IsCurrent(source))
            return Task.CompletedTask;
        Week = KitchenCalendar.StartOfWeek(date);
        navigation.OpenPlannedDay(date);
        return Render();
    }

    internal Task Back(ScreenContext source) => IsCurrent(source) ? Back() : Task.CompletedTask;
    internal Task Refresh(ScreenContext source) => IsCurrent(source) && !writing ? Render() : Task.CompletedTask;

    internal Task ShowSheet(ScreenContext source, string title, Action<VerticalStackLayout> fill) =>
        IsCurrent(source) ? sheet.Show(title, fill) : Task.CompletedTask;

    internal void HideSheet(ScreenContext source)
    {
        if (IsCurrent(source))
            sheet.Hide();
    }

    internal async Task Write(ScreenContext source, Action? success, Func<Task> command, Func<Task>? after)
    {
        if (writing || !IsCurrent(source))
            return;
        writing = true;
        try
        {
            await command();
            success?.Invoke();
        }
        catch (Exception ex) when (UiErrors.IsExpected(ex))
        {
            await DisplayAlertAsync("Домашняя кухня", UiErrors.Message(ex), "OK");
            return;
        }
        finally
        {
            writing = false;
        }
        if (after is not null && IsCurrent(source))
            await after();
    }

    private Task Open(Route destination, bool root = false)
    {
        if (writing)
            return Task.CompletedTask;
        navigation.Open(destination, reset: root);
        return Render();
    }

    private Task SwitchTab(Screen destination)
    {
        if (writing)
            return Task.CompletedTask;
        if (destination == Screen.Week && navigation.Current.Kind is not Screen.Day and not Screen.Week)
            Week = KitchenCalendar.StartOfWeek(DateOnly.FromDateTime(DateTime.Today));
        return Open(new Route(destination), root: true);
    }

    private Task Back()
    {
        if (writing)
            return Task.CompletedTask;
        if (sheet.IsOpen)
        {
            sheet.Hide();
            return Task.CompletedTask;
        }
        return navigation.TryBack() ? Render() : SwitchTab(Screen.Recipes);
    }

    private async Task Render()
    {
        active?.Dispose();
        sheet.Hide();
        var route = navigation.Current;
        var chrome = new KitchenChrome(Back);
        var context = new ScreenContext(this, chrome, api, route, navigation.ActiveTab);
        active = context;
        host.Clear();
        host.Add(chrome.Root);
        var title = route.Kind switch
        {
            Screen.Search => "Поиск",
            Screen.Match => "Из продуктов дома",
            Screen.Detail => "Рецепт",
            Screen.Cooking => "Готовим",
            Screen.Day => "Меню дня",
            Screen.Collection => "Коллекция",
            Screen.Editor => "Мой рецепт",
            Screen.Shopping when navigation.Previous?.Kind == Screen.Detail => "Покупки",
            Screen.Pantry when navigation.Previous?.Kind == Screen.Match => "Ингредиенты",
            Screen.Recipes when route.IsPickingMenu => "Меню дня",
            _ => null,
        };
        if (title is not null)
            chrome.Header(title);
        if (route.Kind != Screen.Cooking)
            chrome.AddTabs(navigation.ActiveTab, SwitchTab);

        var loading = Copy("Загрузка…", 14, Muted);
        context.Body.Add(loading);
        try
        {
            await OpenFeature(context);
        }
        catch (Exception ex) when (UiErrors.IsExpected(ex))
        {
            if (IsCurrent(context))
            {
                context.Body.Clear();
                context.Body.Add(Empty(UiErrors.Message(ex)));
                context.Body.Add(ButtonFor("Повторить", context.Refresh));
            }
        }
        finally
        {
            context.Body.Remove(loading);
        }
    }

    private static Task OpenFeature(ScreenContext view) => view.Route.Kind switch
    {
        Screen.Recipes => new CatalogScreens(view).Recipes(),
        Screen.Search => new CatalogScreens(view).Search(),
        Screen.Match => new CatalogScreens(view).Match(),
        Screen.Detail => new RecipeDetailsScreen(view).Show(),
        Screen.Cooking => new CookingScreen(view).Show(),
        Screen.Pantry => new PantryScreen(view).Show(),
        Screen.Week => new PlannerScreens(view).Week(),
        Screen.Day => new PlannerScreens(view).Day(),
        Screen.Shopping => new ShoppingScreen(view).Show(),
        Screen.Book => new BookScreens(view).Book(),
        Screen.Collection => new BookScreens(view).Collection(),
        Screen.Editor => new RecipeEditorScreen(view).Show(),
        _ => throw new ArgumentOutOfRangeException(nameof(view)),
    };
}
