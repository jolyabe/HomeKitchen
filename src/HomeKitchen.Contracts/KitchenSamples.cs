namespace HomeKitchen.Contracts;

public static class KitchenSamples
{
    public static DateOnly WeekContaining(DateOnly date) => date.AddDays(-((int)date.DayOfWeek + 6) % 7);

    public static FoodDto[] Foods()
    {
        const string dairy = "Яйца и молочные продукты";
        const string vegetables = "Овощи";
        return
        [
            Food("eggs", "Яйца", dairy), Food("cheese", "Сыр", dairy),
            Food("tomato", "Помидоры", vegetables), Food("butter", "Сливочное масло", dairy),
            Food("bread", "Хлеб", "Хлеб и выпечка"), Food("pasta", "Паста", "Крупы и макароны"),
            Food("garlic", "Чеснок", vegetables), Food("apple", "Яблоко", "Фрукты"),
            Food("cucumber", "Огурцы", vegetables), Food("herbs", "Зелень", vegetables),
            Food("oil", "Оливковое масло", "Масла")
        ];
    }

    public static RecipeDto[] Recipes() =>
    [
            Recipe("toast", "Горячие тосты с сыром и помидорами", 12, 2,
                "Подготовить хлеб и помидор, собрать тосты и подрумянить до расплавления сыра.",
                [Ingredient("bread", "Хлеб", "4 ломтика"), Ingredient("cheese", "Сыр", "80 г"), Ingredient("tomato", "Помидор", "1 шт.")],
                [new("Подготовьте продукты", "Нарежьте помидор и приготовьте четыре ломтика хлеба."),
                 new("Соберите тосты", "Разложите помидор и натёртый сыр по ломтикам."),
                 new("Подрумяньте тосты", "Запекайте, пока хлеб не подрумянится и сыр не расплавится.")]),
            Recipe("omelet", "Омлет с сыром и помидорами", 15, 2,
                "Слегка взбейте яйца. Добавьте помидоры и сыр, затем приготовьте омлет на сливочном масле.",
                [Ingredient("eggs", "Яйца", "3 шт."), Ingredient("cheese", "Сыр", "50 г"), Ingredient("tomato", "Помидор", "1 шт."), Ingredient("butter", "Сливочное масло", "15 г")],
                [new("Подготовьте продукты", "Нарежьте помидоры и натрите сыр. Взбейте яйца вилкой."),
                 new("Приготовьте омлет", "Растопите масло и влейте яйца. Добавьте сыр и помидоры."),
                 new("Подавайте", "Когда яйца схватятся, сложите омлет и переложите на тарелку.")]),
            Recipe("pasta", "Паста с томатами", 25, 2,
                "Отварите пасту, приготовьте соус из томатов и чеснока, затем всё смешайте.",
                [Ingredient("pasta", "Паста", "200 г"), Ingredient("tomato", "Помидоры", "3 шт."), Ingredient("garlic", "Чеснок", "2 зубчика")],
                [new("Отварите пасту", "Сварите пасту по инструкции на упаковке."),
                 new("Приготовьте соус", "Прогрейте измельчённый чеснок и нарезанные томаты."),
                 new("Смешайте", "Добавьте пасту к томатам и перемешайте.")])
    ];

    public static (DateOnly Date, string Meal, string RecipeId)[] Menu(DateOnly today)
    {
        var monday = WeekContaining(today);
        return
        [
            (monday, Meals.Breakfast, "omelet"),
            (monday.AddDays(1), Meals.Dinner, "pasta"),
            (monday.AddDays(2), Meals.Breakfast, "omelet"),
        ];
    }

    private static FoodDto Food(string id, string name, string category) =>
        new(id, name, category, AtHome(id));

    private static IngredientDto Ingredient(string id, string name, string amount) =>
        new(id, name, amount, AtHome(id));

    private static bool AtHome(string id) => id is "eggs" or "cheese" or "tomato" or "butter";

    private static RecipeDto Recipe(string id, string title, int minutes, int servings, string summary,
        IngredientDto[] ingredients, StepDto[] steps) =>
        new(id, title, minutes, servings, $"dish_{id}.jpg", summary, false, false, ingredients, steps);
}
