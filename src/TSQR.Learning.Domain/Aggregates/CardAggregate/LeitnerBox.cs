namespace TSQR.Learning.Domain.Aggregates.CardAggregate;

public sealed class LeitnerBox : ValueObject
{
    public const int Min = 1;
    public const int Max = 5;

    public static LeitnerBox First => new(Min);

    public int Number { get; }

    private LeitnerBox(int number) => Number = number;

    public static Result<LeitnerBox> Create(int number)
    {
        if (number < Min || number > Max)
            return new ValidationError(nameof(number), "Box must be between 1 and 5.");

        return new LeitnerBox(number);
    }

    public LeitnerBox Promote() => new(Math.Min(Number + 1, Max));

    public LeitnerBox Reset() => First;

    public TimeSpan Interval => TimeSpan.FromDays(1 << (Number - 1));

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Number;
    }
}
