using HomeKitchen.Contracts;

namespace HomeKitchen.Presentation;

public sealed class RecipeSearch(Func<string, bool, CancellationToken, Task<RecipeDto[]>> load) : IDisposable
{
    private readonly object gate = new();
    private CancellationTokenSource? active;
    private bool closed;

    public async Task<RecipeDto[]?> Fetch(string query, bool quick, TimeSpan delay = default)
    {
        CancellationTokenSource request;
        lock (gate)
        {
            if (closed)
                return null;
            active?.Cancel();
            request = new CancellationTokenSource();
            active = request;
        }

        try
        {
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, request.Token);
            var results = await load(query, quick, request.Token);
            return IsCurrent(request) ? results : null;
        }
        catch (Exception ex) when (ex is OperationCanceledException or HttpRequestException or
            IOException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (!IsCurrent(request))
                return null;
            throw;
        }
        finally
        {
            lock (gate)
            {
                if (ReferenceEquals(active, request))
                    active = null;
                request.Dispose();
            }
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            closed = true;
            active?.Cancel();
            active = null;
        }
    }

    private bool IsCurrent(CancellationTokenSource request)
    {
        lock (gate)
            return !closed && ReferenceEquals(active, request);
    }
}
