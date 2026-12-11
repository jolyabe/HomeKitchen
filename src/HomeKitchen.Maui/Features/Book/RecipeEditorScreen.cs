using HomeKitchen.Contracts;
using HomeKitchen.Presentation;
using static HomeKitchen.Maui.KitchenUi;

namespace HomeKitchen.Maui.Features.Book;

internal sealed class RecipeEditorScreen(ScreenContext view)
{
    private static readonly FilePickerFileType RecipePhotoTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.Android] = ["image/jpeg", "image/png"],
        [DevicePlatform.iOS] = ["public.jpeg", "public.png"],
    });

    internal Task Show()
    {
        var draft = view.Route.Draft;
        var title = Field("Салат из огурцов и зелени", draft?.Title);
        var minutes = Field("10", draft?.Minutes.ToString(), numeric: true);
        var servings = Field("2", (draft?.Servings ?? 2).ToString(), numeric: true);
        var photo = new Image { Source = view.Cards.ImageSourceFor(draft?.Image), HeightRequest = 64, Aspect = Aspect.AspectFill };
        var ingredientFields = new List<(Entry Name, Entry Amount)>();
        var stepFields = new List<(Entry Title, Editor Instruction)>();
        var ingredients = Stack(7);
        var steps = Stack(8);
        byte[]? pendingPhoto = null;
        string? uploadedId = null;

        view.Body.Add(FormField("Название", title));
        var photoField = Stack(4, Copy("Фото блюда", 12, CherryDark, bold: true),
            Card(photo, Rose, radius: 5));
        photo.IsVisible = photo.Source is not null;
        photoField.Add(ButtonFor("Выбрать фото", async () =>
        {
            try
            {
                var file = await FilePicker.Default.PickAsync(new PickOptions
                {
                    FileTypes = RecipePhotoTypes,
                    PickerTitle = "Фото блюда",
                });
                if (file is null)
                    return;
                await using var stream = await file.OpenReadAsync();
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(chunk)) > 0)
                {
                    if (buffer.Length + read > 5 * 1024 * 1024)
                        throw new InvalidOperationException("Размер файла должен быть не больше 5 МБ.");
                    buffer.Write(chunk, 0, read);
                }
                pendingPhoto = buffer.ToArray();
                uploadedId = null;
                var bytes = pendingPhoto;
                photo.Source = ImageSource.FromStream(() => new MemoryStream(bytes, writable: false));
                photo.IsVisible = true;
            }
            catch (Exception ex) when (UiErrors.IsExpected(ex))
            {
                await view.Alert("Фото блюда", UiErrors.Message(ex));
            }
        }, soft: true, height: 42));
        view.Body.Add(Pair(photoField, Pair(FormField("Время, мин", minutes), FormField("Порции", servings), equal: true), equal: true));
        view.Body.Add(Section("Ингредиенты"));
        view.Body.Add(ingredients);
        if (draft is not null)
            foreach (var item in draft.Ingredients)
                AddIngredient(item.Name, item.Amount);
        else
            AddIngredient();
        view.Body.Add(ButtonFor("Добавить ингредиент", () => { AddIngredient(); return Task.CompletedTask; }, soft: true, height: 44));
        view.Body.Add(Section("Шаги приготовления"));
        view.Body.Add(steps);
        if (draft is not null)
            foreach (var item in draft.Steps)
                AddStep(item.Title, item.Instruction);
        else
            AddStep();
        view.Body.Add(Pair(ButtonFor("Добавить шаг", () => { AddStep(); return Task.CompletedTask; }, soft: true),
            ButtonFor("Посмотреть шаги", async () =>
            {
                if (await ValidInput() is not { } input)
                    return;
                await view.ShowSheet("Шаги приготовления", sheet =>
                {
                    var details = Stack(7);
                    foreach (var step in input.Steps)
                    {
                        details.Add(Section(step.Title));
                        details.Add(Copy(step.Instruction, 14, Muted));
                    }
                    sheet.Add(new ScrollView { Content = details, MaximumHeightRequest = 300 });
                });
            }, soft: true), equal: true));
        view.Footer(ButtonFor("Сохранить", async () =>
        {
            if (await ValidInput() is not { } input)
                return;
            var form = view.Body;
            form.IsEnabled = false;
            try
            {
                await view.Write(null, async () =>
                {
                    if (pendingPhoto is not null)
                        uploadedId ??= await view.Api.UploadPhoto(pendingPhoto);
                    await view.Api.SaveRecipe(draft?.Id, input with { PhotoId = uploadedId });
                }, () => view.Tab(Screen.Book));
            }
            finally
            {
                form.IsEnabled = true;
            }
        }));
        return Task.CompletedTask;

        void AddIngredient(string? name = null, string? amount = null)
        {
            var nameField = Field("Например, огурцы", name);
            var amountField = Field("Количество", amount);
            var line = Columns(GridLength.Star, 115);
            line.ColumnSpacing = 7;
            line.Add(Card(nameField, padding: new Thickness(8, 0), outline: true), 0);
            line.Add(Card(amountField, padding: new Thickness(8, 0), outline: true), 1);
            ingredientFields.Add((nameField, amountField));
            ingredients.Add(line);
        }

        void AddStep(string? name = null, string? instruction = null)
        {
            var stepTitle = Field($"Шаг {stepFields.Count + 1}", name);
            var stepText = TextArea("Что нужно сделать", instruction);
            stepFields.Add((stepTitle, stepText));
            steps.Add(FormField($"Шаг {stepFields.Count}", stepTitle));
            steps.Add(Card(stepText, padding: new Thickness(8, 0), outline: true));
        }

        async Task<RecipeInput?> ValidInput()
        {
            var names = ingredientFields.Where(x => !string.IsNullOrWhiteSpace(x.Name.Text))
                .Select(x => new IngredientInput(x.Name.Text.Trim(), x.Amount.Text?.Trim() ?? "")).ToArray();
            var instructions = stepFields.Where(x => !string.IsNullOrWhiteSpace(x.Instruction.Text))
                .Select((x, i) => new StepDto(string.IsNullOrWhiteSpace(x.Title.Text) ? $"Шаг {i + 1}" : x.Title.Text.Trim(),
                    x.Instruction.Text.Trim())).ToArray();
            if (!string.IsNullOrWhiteSpace(title.Text) && int.TryParse(minutes.Text, out var time) && time is >= 1 and <= 600 &&
                int.TryParse(servings.Text, out var count) && count is >= 1 and <= 50 && names.Length > 0 && instructions.Length > 0)
                return new RecipeInput(title.Text.Trim(), time, count, null, names, instructions);
            await view.Alert("Проверьте рецепт", "Введите название, время, порции, хотя бы один ингредиент и один шаг.");
            return null;
        }
    }

    private static View FormField(string title, View field) =>
        Stack(4, Copy(title, 12, CherryDark, bold: true), Card(field, padding: new Thickness(10, 0), outline: true));
}
