using HomeKitchen.Contracts;

namespace HomeKitchen.Api.Features.Photos;

internal static class PhotoEndpoints
{
    private const int MaxPhotoSize = 5 * 1024 * 1024;

    internal static void MapPhotos(this RouteGroupBuilder api)
    {
        var routes = api.MapGroup("/photos");
        routes.MapPost("", UploadPhoto);
        routes.MapGet("/{id}", async (string id, KitchenDb db) =>
            await db.Photos.FindAsync(id) is { } photo ? Results.File(photo.Bytes, photo.ContentType) : Results.NotFound());
    }

    private static async Task<IResult> UploadPhoto(HttpRequest request, KitchenDb db, CancellationToken cancellationToken)
    {
        if (request.ContentLength is > MaxPhotoSize)
            return ApiErrors.Invalid("photo", "Размер файла должен быть не больше 5 МБ.");
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxPhotoSize)
                return ApiErrors.Invalid("photo", "Размер файла должен быть не больше 5 МБ.");
            buffer.Write(chunk, 0, read);
        }
        var bytes = buffer.ToArray();
        var type = PhotoType(bytes);
        if (type is null)
            return ApiErrors.Invalid("photo", "Выберите фотографию JPEG или PNG.");

        var id = Guid.NewGuid().ToString("N");
        db.Photos.Add(new Photo { Id = id, ContentType = type, Bytes = bytes });
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/photos/{id}", new PhotoDto(id));
    }

    private static string? PhotoType(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return "image/png";
        if (bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 }))
            return "image/jpeg";
        return null;
    }
}
