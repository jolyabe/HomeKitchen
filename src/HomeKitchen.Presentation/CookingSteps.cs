namespace HomeKitchen.Presentation;

public sealed class CookingSteps
{
    private readonly int count;

    public CookingSteps(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        this.count = count;
    }

    public int Index { get; private set; }
    public bool IsLast => Index == count - 1;

    public bool TryNext()
    {
        if (IsLast)
            return false;
        Index++;
        return true;
    }

    public bool TryPrevious()
    {
        if (Index == 0)
            return false;
        Index--;
        return true;
    }
}
