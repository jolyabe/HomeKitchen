using HomeKitchen.Api;
using HomeKitchen.Api.Features.Menu;
using HomeKitchen.Api.Features.Pantry;
using HomeKitchen.Api.Features.Photos;
using HomeKitchen.Api.Features.Recipes;
using HomeKitchen.Api.Features.Shopping;
using HomeKitchen.Api.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<KitchenDb>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IHostEnvironment>();
    var path = Path.GetFullPath(configuration["Kitchen:DatabasePath"] ?? "data/kitchen.db", environment.ContentRootPath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    options.UseSqlite(new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString());
});
builder.Services.AddScoped<FoodCatalog>();
builder.Services.AddScoped<PantryService>();
builder.Services.AddScoped<RecipeCatalog>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<ShoppingService>();
var app = builder.Build();

app.UseExceptionHandler();
app.MapGet("/health", () => TypedResults.Ok(new { status = "healthy" }));
var api = app.MapGroup("/api");
api.MapRecipes();
api.MapPantry();
api.MapMenu();
api.MapShopping();
api.MapPhotos();
await using (var scope = app.Services.CreateAsyncScope())
    await KitchenDatabase.Initialize(scope.ServiceProvider.GetRequiredService<KitchenDb>());
await app.RunAsync();

public partial class Program;
