using Dapper;
using TSQR.Learning.Infrastructure.Dapper;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.WebApi.Queries;

public record GetPracticeQueueQuery(int CommunityId, Guid OwnerSub, int Limit);

public sealed class GetPracticeQueueHandler(ISqlUnitOfWork uow, TimeProvider timeProvider)
    : IInteractor<GetPracticeQueueQuery, List<PracticeCard>>
{
    public const int MaxLimit = 50;

    public async Task<List<PracticeCard>> ExecuteAsync(GetPracticeQueueQuery request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var sql = @"
            SELECT q.CardId, q.DeckId, q.DeckName, q.Cue, q.Box
            FROM (
                SELECT c.Id AS CardId, c.DeckId, d.Name AS DeckName, c.Cue, c.Box, c.DueAt,
                       ROW_NUMBER() OVER (PARTITION BY c.DeckId ORDER BY c.DueAt, c.Id) AS DeckRank
                FROM Cards c
                JOIN Decks d ON d.Id = c.DeckId AND d.DeletedAt IS NULL AND d.CommunityId = @CommunityId
                WHERE c.CommunityId = @CommunityId AND c.OwnerSub = @OwnerSub
                  AND c.DeletedAt IS NULL AND c.DueAt <= @Now
            ) q
            ORDER BY q.DeckRank, q.DueAt, q.CardId
            LIMIT @Limit";

        var items = await uow.Connection.QueryAsync<PracticeCard>(
            sql,
            new
            {
                request.CommunityId,
                request.OwnerSub,
                Now = timeProvider.GetUtcNow().UtcDateTime,
                Limit = Math.Clamp(request.Limit, 1, MaxLimit)
            });

        return items.AsList();
    }
}
