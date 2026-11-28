namespace TSQR.Learning.Domain.Aggregates.CardAggregate;

public sealed class ReviewId(int value) : ValueObject, IIntegerId
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
