using Microsoft.AspNetCore.Http.HttpResults;

namespace HomeKitchen.Api;

internal static class ApiErrors
{
    internal static ValidationProblem Invalid(string key, string reason) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [key] = [reason] });
}
