namespace TSQR.Learning.IntegrationTests;

public sealed record Learner(Guid Sub, int CommunityId)
{
    private static int _nextCommunityId = 999;

    public static Learner New() =>
        new(Guid.NewGuid(), Interlocked.Increment(ref _nextCommunityId));
}
