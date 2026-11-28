using Dapper;
using TSQR.Learning.Infrastructure.Dapper;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.WebApi.Queries;

public record GetLearningStatsQuery(int CommunityId, Guid OwnerSub);

public sealed class GetLearningStatsHandler(ISqlUnitOfWork uow, TimeProvider timeProvider)
    : IInteractor<GetLearningStatsQuery, LearningStats>
{
    private static readonly (int Confidence, string Name)[] ConfidenceLevels =
        [(1, "Low"), (2, "Medium"), (3, "High")];

    public async Task<LearningStats> ExecuteAsync(GetLearningStatsQuery request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            request.CommunityId,
            request.OwnerSub,
            Now = timeProvider.GetUtcNow().UtcDateTime
        };
        var connection = uow.Connection;

        var totalDecks = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)::int FROM Decks
              WHERE CommunityId = @CommunityId AND OwnerSub = @OwnerSub AND DeletedAt IS NULL",
            parameters);

        var totalCards = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)::int FROM Cards
              WHERE CommunityId = @CommunityId AND OwnerSub = @OwnerSub AND DeletedAt IS NULL",
            parameters);

        var dueNow = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)::int FROM Cards
              WHERE CommunityId = @CommunityId AND OwnerSub = @OwnerSub AND DeletedAt IS NULL
                AND DueAt <= @Now",
            parameters);

        var totalReviews = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)::int FROM Reviews
              WHERE CommunityId = @CommunityId AND OwnerSub = @OwnerSub",
            parameters);

        var rows = (await connection.QueryAsync<CalibrationCount>(
            @"SELECT Confidence, COUNT(*)::int AS Reviews,
                     COUNT(*) FILTER (WHERE WasCorrect)::int AS Correct
              FROM Reviews
              WHERE CommunityId = @CommunityId AND OwnerSub = @OwnerSub
              GROUP BY Confidence",
            parameters)).ToDictionary(row => row.Confidence);

        var calibration = ConfidenceLevels
            .Select(level => rows.TryGetValue(level.Confidence, out var row)
                ? new CalibrationRow(level.Confidence, level.Name, row.Reviews, row.Correct)
                : new CalibrationRow(level.Confidence, level.Name, 0, 0))
            .ToList();

        return new LearningStats(totalDecks, totalCards, dueNow, totalReviews, calibration);
    }

    private sealed record CalibrationCount(int Confidence, int Reviews, int Correct);
}
