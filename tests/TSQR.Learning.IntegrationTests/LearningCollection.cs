namespace TSQR.Learning.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class LearningCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Learning API";
}
