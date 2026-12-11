using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Recipes;

internal sealed class CookingScreen(ScreenContext view)
{
    internal async Task Show()
    {
        var recipe = view.Route.Draft ?? await view.Api.Recipe(view.Route.Id!);
        var progress = new CookingSteps(recipe.Steps.Length);
        view.Header(recipe.Id switch
        {
            "toast" => "Готовим тосты",
            "omelet" => "Готовим омлет",
            _ => "Готовим",
        });
        var content = Stack(14);
        view.Body.Add(content);
        DrawStep();

        void DrawStep()
        {
            var step = recipe.Steps[progress.Index];
            content.Clear();
            content.Add(Pair(Copy($"ШАГ {progress.Index + 1} ИЗ {recipe.Steps.Length}", 12, CherryDark, bold: true),
                Copy($"◷ {recipe.Minutes} мин", 12, Muted, bold: true)));
            var bars = Columns(recipe.Steps.Select(_ => GridLength.Star).ToArray());
            bars.ColumnSpacing = 6;
            for (var i = 0; i < recipe.Steps.Length; i++)
                bars.Add(new BoxView { HeightRequest = 4, CornerRadius = 2, Color = i <= progress.Index ? Cherry : Line }, i);
            content.Add(bars);
            content.Add(view.Cards.Artwork(recipe.Image, 228));
            content.Add(Headline(step.Title, 27));
            content.Add(Copy(step.Instruction, 16, Muted));
            content.Add(Card(Copy(string.Join(" · ", recipe.Ingredients.Select(x => x.Name)), 13, CherryDark, bold: true),
                Rose, padding: 14));
            view.Footer(Pair(ButtonFor("Назад", Previous, outlined: true),
                ButtonFor(progress.IsLast ? "Готово" : "Далее", Next), equal: true));
        }

        Task Previous()
        {
            if (!progress.TryPrevious())
                return view.Back();
            DrawStep();
            return Task.CompletedTask;
        }

        Task Next()
        {
            if (!progress.TryNext())
                return view.Back();
            DrawStep();
            return Task.CompletedTask;
        }
    }
}
