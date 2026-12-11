using HomeKitchen.Contracts;

namespace HomeKitchen.Presentation.Tests;

public sealed class RecipeSearchTests
{
    [Fact]
    public async Task Delayed_previous_search_cannot_replace_the_latest_result()
    {
        var previous = new TaskCompletionSource<RecipeDto[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken previousCancellation = default;
        using var search = new RecipeSearch((query, _, token) =>
        {
            if (query == "тосты")
                return Task.FromResult(new[] { Recipe("toast") });
            previousCancellation = token;
            return previous.Task;
        });

        var starting = search.Fetch("", false);
        var newest = await search.Fetch("тосты", true);
        Assert.True(previousCancellation.IsCancellationRequested);
        Assert.Equal("toast", Assert.Single(newest!).Id);

        previous.SetResult([Recipe("pasta")]);
        Assert.Null(await starting);
    }

    [Fact]
    public async Task Departing_search_discards_a_request_that_ignores_cancellation()
    {
        var response = new TaskCompletionSource<RecipeDto[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var search = new RecipeSearch((_, _, _) => response.Task);
        var request = search.Fetch("тосты", false);

        search.Dispose();
        response.SetResult([Recipe("toast")]);

        Assert.Null(await request);
    }

    [Fact]
    public async Task Failure_of_the_current_search_is_available_to_the_view()
    {
        using var search = new RecipeSearch((_, _, _) =>
            Task.FromException<RecipeDto[]>(new HttpRequestException("API offline")));

        await Assert.ThrowsAsync<HttpRequestException>(() => search.Fetch("тосты", false));
    }

    private static RecipeDto Recipe(string id) => new(id, id, 10, 2, null, "", false, false, [], []);
}
