namespace HomeKitchen.Presentation.Tests;

public sealed class NavigationTests
{
    [Fact]
    public void Back_from_shopping_returns_to_the_same_recipe()
    {
        var navigation = new KitchenNavigation();
        navigation.Open(new Route(Screen.Detail, "toast", Section: Screen.Book));
        navigation.Open(new Route(Screen.Shopping));
        Assert.Equal(Screen.Shopping, navigation.ActiveTab);

        Assert.True(navigation.TryBack());
        Assert.Equal("toast", navigation.Current.Id);
        Assert.Equal(Screen.Book, navigation.ActiveTab);
    }

    [Fact]
    public void Tab_selection_drops_the_old_back_stack()
    {
        var navigation = new KitchenNavigation();
        navigation.Open(new Route(Screen.Match));
        navigation.Open(new Route(Screen.Detail, "toast"));
        navigation.Open(new Route(Screen.Book), reset: true);

        Assert.False(navigation.TryBack());
        Assert.Equal(Screen.Book, navigation.Current.Kind);
    }

    [Fact]
    public void Closing_a_recipe_keeps_the_current_search_filter()
    {
        var search = new SearchOptions { Query = "тосты", Quick = true };
        var navigation = new KitchenNavigation();
        navigation.Open(new Route(Screen.Search, Search: search));
        navigation.Open(new Route(Screen.Detail, "toast"));

        Assert.True(navigation.TryBack());
        Assert.Equal("тосты", navigation.Current.Search!.Query);
        Assert.True(navigation.Current.Search.Quick);
    }

    [Fact]
    public void Confirmed_menu_day_returns_to_its_week()
    {
        var navigation = new KitchenNavigation();
        navigation.Open(new Route(Screen.Detail, "toast"));

        navigation.OpenPlannedDay(new DateOnly(2026, 12, 9));

        Assert.Equal(Screen.Day, navigation.Current.Kind);
        Assert.Equal(new DateOnly(2026, 12, 9), navigation.Current.Date);
        Assert.True(navigation.TryBack());
        Assert.Equal(Screen.Week, navigation.Current.Kind);
        Assert.Null(navigation.Previous);
    }
}
