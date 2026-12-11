using System.Net;

namespace HomeKitchen.Maui;

internal static class UiErrors
{
    internal static bool IsExpected(Exception ex) =>
        ex is HttpRequestException or OperationCanceledException or InvalidOperationException or
            System.Text.Json.JsonException or IOException or UnauthorizedAccessException;

    internal static string Message(Exception ex) => ex switch
    {
        HttpRequestException { StatusCode: null } or OperationCanceledException =>
            "Не удалось подключиться к локальному API. Проверьте, что сервер запущен.",
        HttpRequestException { StatusCode: HttpStatusCode.PreconditionFailed } =>
            "В этом приёме пищи уже выбрали другое блюдо. Проверьте меню и попробуйте ещё раз.",
        HttpRequestException => "Не удалось выполнить запрос. Попробуйте ещё раз.",
        _ => ex.Message,
    };
}
