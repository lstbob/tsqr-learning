namespace TSQR.Learning.Infrastructure.Dapper.Repositories;

public sealed class CardRepository(ISqlUnitOfWork uow) : IRepository<Card, CardId>
{
    private const string DeletedBy = "system";

    public IUnitOfWork UnitOfWork => uow;

    public async Task<Card?> GetByIdAsync(CardId id, CancellationToken cancellationToken = default)
    {
        var row = await uow.Connection.QuerySingleOrDefaultAsync<CardRow>(
            @"SELECT Id, DeckId, CommunityId, OwnerSub, Cue, ExpectedAnswer, Box, DueAt,
                     ReviewCount, LapseCount, LastReviewedAt, CreatedAt,
                     xmin::text::bigint AS RowVersion
              FROM Cards
              WHERE Id = @Id AND DeletedAt IS NULL",
            new { Id = id.Value });

        return row is null
            ? null
            : Card.Rehydrate(
                new CardId(row.Id),
                new DeckId(row.DeckId),
                row.CommunityId,
                row.OwnerSub,
                row.Cue,
                row.ExpectedAnswer,
                row.Box,
                row.DueAt,
                row.ReviewCount,
                row.LapseCount,
                row.LastReviewedAt,
                row.CreatedAt,
                row.RowVersion);
    }

    public async Task AddAsync(Card entity, CancellationToken cancellationToken = default)
    {
        var id = await uow.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO Cards (DeckId, CommunityId, OwnerSub, Cue, ExpectedAnswer, Box, DueAt,
                                 ReviewCount, LapseCount, LastReviewedAt, CreatedAt)
              VALUES (@DeckId, @CommunityId, @OwnerSub, @Cue, @ExpectedAnswer, @Box, @DueAt,
                      @ReviewCount, @LapseCount, @LastReviewedAt, @CreatedAt)
              RETURNING Id",
            new
            {
                DeckId = entity.DeckId.Value,
                entity.CommunityId,
                entity.OwnerSub,
                entity.Cue,
                entity.ExpectedAnswer,
                Box = entity.Box.Number,
                entity.DueAt,
                entity.ReviewCount,
                entity.LapseCount,
                entity.LastReviewedAt,
                entity.CreatedAt
            });

        entity.SetAssignedId(new CardId(id));
        entity.SetRowVersion(uow.Connection.ExecuteScalar<long>(
            "SELECT xmin::text::bigint FROM Cards WHERE Id = @Id",
            new { Id = id }));
        entity.MarkCreated();
    }

    public void Update(Card entity)
    {
        var newRowVersion = uow.Connection.ExecuteScalar<long>(
            @"UPDATE Cards
              SET Box = @Box, DueAt = @DueAt, ReviewCount = @ReviewCount,
                  LapseCount = @LapseCount, LastReviewedAt = @LastReviewedAt
              WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion
              RETURNING xmin::text::bigint",
            new
            {
                Id = entity.Id.Value,
                Box = entity.Box.Number,
                entity.DueAt,
                entity.ReviewCount,
                entity.LapseCount,
                entity.LastReviewedAt,
                entity.RowVersion
            });

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException("Cards");

        entity.SetRowVersion(newRowVersion);
        PersistPendingReviews(entity);
    }

    public void Delete(Card entity)
    {
        var affected = uow.Connection.Execute(
            @"UPDATE Cards SET DeletedAt = NOW(), DeletedBy = @DeletedBy
              WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion",
            new { Id = entity.Id.Value, entity.RowVersion, DeletedBy });

        if (affected == 0)
            throw new ConcurrencyConflictException("Cards");
    }

    private void PersistPendingReviews(Card card)
    {
        foreach (var review in card.PendingReviews)
        {
            var id = uow.Connection.ExecuteScalar<int>(
                @"INSERT INTO Reviews (CardId, CommunityId, OwnerSub, GivenAnswer, Confidence,
                                       WasCorrect, BoxBefore, BoxAfter, ReviewedAt)
                  VALUES (@CardId, @CommunityId, @OwnerSub, @GivenAnswer, @Confidence,
                          @WasCorrect, @BoxBefore, @BoxAfter, @ReviewedAt)
                  RETURNING Id",
                new
                {
                    CardId = card.Id.Value,
                    review.CommunityId,
                    review.OwnerSub,
                    review.GivenAnswer,
                    Confidence = (int)review.Confidence,
                    review.WasCorrect,
                    review.BoxBefore,
                    review.BoxAfter,
                    review.ReviewedAt
                });

            review.SetAssignedId(new ReviewId(id));
        }

        card.ClearPendingReviews();
    }

    private sealed record CardRow(
        int Id,
        int DeckId,
        int CommunityId,
        Guid OwnerSub,
        string Cue,
        string ExpectedAnswer,
        int Box,
        DateTime DueAt,
        int ReviewCount,
        int LapseCount,
        DateTime? LastReviewedAt,
        DateTime CreatedAt,
        long RowVersion);
}
