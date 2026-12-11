namespace HomeKitchen.Presentation.Tests;

public sealed class CookingStepsTests
{
    [Fact]
    public void Can_review_earlier_steps_without_leaving_the_recipe()
    {
        var steps = new CookingSteps(3);

        Assert.False(steps.TryPrevious());
        Assert.True(steps.TryNext());
        Assert.True(steps.TryNext());
        Assert.True(steps.IsLast);
        Assert.False(steps.TryNext());
        Assert.Equal(2, steps.Index);
        Assert.True(steps.TryPrevious());
        Assert.Equal(1, steps.Index);
        Assert.False(steps.IsLast);
    }

    [Fact]
    public void A_one_step_recipe_can_be_completed_immediately()
    {
        var steps = new CookingSteps(1);

        Assert.True(steps.IsLast);
        Assert.False(steps.TryNext());
        Assert.Equal(0, steps.Index);
    }
}
