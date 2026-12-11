using HomeKitchen.Contracts;
using HomeKitchen.Presentation;

namespace HomeKitchen.Maui;

internal sealed class ScreenContext(KitchenShell shell, KitchenChrome chrome, IKitchenData api, Route route, Screen activeTab) : IDisposable
{
    private readonly List<IDisposable> pageResources = [];

    internal Route Route { get; } = route;
    internal IKitchenData Api { get; } = api;
    internal VerticalStackLayout Body => chrome.Body;
    internal bool IsCurrent => shell.IsCurrent(this);
    internal DateOnly Week { get => shell.Week; set => shell.Week = value; }
    internal RecipeCards Cards { get; } = new(api);

    internal Task Go(Route destination, bool root = false) => shell.Go(this, destination, root);
    internal Task Tab(Screen destination) => shell.Tab(this, destination);
    internal Task OpenPlannedDay(DateOnly date) => shell.OpenPlannedDay(this, date);
    internal Task Back() => shell.Back(this);
    internal Task Refresh() => shell.Refresh(this);
    internal void Header(string title, View? action = null) => chrome.Header(title, action);
    internal void Footer(params View[] children) => chrome.Footer(children);
    internal Task ShowSheet(string title, Action<VerticalStackLayout> fill) => shell.ShowSheet(this, title, fill);
    internal void HideSheet() => shell.HideSheet(this);

    internal Task Write(Action? success, Func<Task> command, Func<Task>? after = null) =>
        shell.Write(this, success, command, after);

    internal Task Alert(string title, string message) => shell.DisplayAlertAsync(title, message, "OK");
    internal Task<bool> Confirm(string title, string message, string accept) =>
        shell.DisplayAlertAsync(title, message, accept, "Отмена");

    internal Task OpenRecipe(string id) => Go(new Route(Screen.Detail, id, Section: activeTab));

    internal View RecipeRow(RecipeDto recipe, bool showStock = false, Func<Task>? action = null) =>
        Cards.Row(recipe, showStock, action ?? (() => OpenRecipe(recipe.Id)));

    internal T Retain<T>(T resource) where T : IDisposable
    {
        pageResources.Add(resource);
        return resource;
    }

    public void Dispose()
    {
        foreach (var resource in pageResources)
            resource.Dispose();
        pageResources.Clear();
    }
}
