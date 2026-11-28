namespace TSQR.Learning.Domain.Aggregates.DeckAggregate;

public sealed class DeckId(int value) : ValueObject, IIntegerId
{
    public int Value => value;

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return value;
    }

    public override string ToString() => value.ToString();
}
