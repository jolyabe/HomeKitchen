using HomeKitchen.Contracts;

namespace HomeKitchen.Presentation;

public enum Screen { Recipes, Search, Match, Detail, Cooking, Pantry, Week, Day, Shopping, Book, Collection, Editor }

public sealed record Route(Screen Kind, string? Id = null, DateOnly? Date = null, string? Meal = null,
    Screen? Section = null, RecipeDto? Draft = null, SearchOptions? Search = null)
{
    public bool IsPickingMenu => Date.HasValue && Meal is not null;
}

public sealed class SearchOptions
{
    public string Query { get; set; } = "";
    public bool Quick { get; set; }
}

public sealed class KitchenNavigation
{
    private readonly Stack<Route> history = new();

    public Route Current { get; private set; } = new(Screen.Recipes);
    public Route? Previous => history.TryPeek(out var route) ? route : null;
    public Screen ActiveTab => Current.Kind switch
    {
        Screen.Pantry => Screen.Pantry,
        Screen.Week or Screen.Day => Screen.Week,
        Screen.Shopping => Screen.Shopping,
        Screen.Book or Screen.Collection or Screen.Editor => Screen.Book,
        _ => Current.Section ?? Screen.Recipes,
    };

    public void Open(Route route, bool reset = false)
    {
        if (reset)
            history.Clear();
        else
            history.Push(Current);
        Current = route;
    }

    public bool TryBack()
    {
        if (!history.TryPop(out var previous))
            return false;
        Current = previous;
        return true;
    }

    public void OpenPlannedDay(DateOnly date)
    {
        Open(new Route(Screen.Week), reset: true);
        Open(new Route(Screen.Day, Date: date));
    }
}
