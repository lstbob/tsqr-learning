using Dapper;
using TSQR.Learning.Infrastructure.Dapper;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.WebApi.Queries;

public record GetDeckCardsQuery(int CommunityId, Guid OwnerSub, int DeckId, int Page, int PageSize);

public sealed class GetDeckCardsHandler(ISqlUnitOfWork uow)
    : IInteractor<GetDeckCardsQuery, PagedResult<CardListItem>?>
{
    public async Task<PagedResult<CardListItem>?> ExecuteAsync(GetDeckCardsQuery request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var parameters = new
        {
            request.CommunityId,
            request.OwnerSub,
            request.DeckId,
            PageSize = pageSize,
            Offset = offset
        };

        var deckExists = await uow.Connection.ExecuteScalarAsync<bool>(
            @"SELECT EXISTS (
                  SELECT 1 FROM Decks d
                  WHERE d.Id = @DeckId AND d.CommunityId = @CommunityId AND d.OwnerSub = @OwnerSub
                    AND d.DeletedAt IS NULL)",
            parameters);
        if (!deckExists)
            return null;

        var totalCount = await uow.Connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Cards c
              WHERE c.DeckId = @DeckId AND c.CommunityId = @CommunityId AND c.OwnerSub = @OwnerSub
                AND c.DeletedAt IS NULL",
            parameters);

        var items = (await uow.Connection.QueryAsync<CardListItem>(
            @"SELECT c.Id, c.Cue, c.ExpectedAnswer, c.Box, c.DueAt, c.ReviewCount, c.LapseCount
              FROM Cards c
              WHERE c.DeckId = @DeckId AND c.CommunityId = @CommunityId AND c.OwnerSub = @OwnerSub
                AND c.DeletedAt IS NULL
              ORDER BY c.Id
              LIMIT @PageSize OFFSET @Offset",
            parameters)).AsList();

        return new PagedResult<CardListItem>(items, totalCount, page, pageSize);
    }
}
