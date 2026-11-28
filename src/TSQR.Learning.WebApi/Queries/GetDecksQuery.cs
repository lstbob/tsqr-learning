using Dapper;
using TSQR.Learning.Infrastructure.Dapper;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.WebApi.Queries;

public record GetDecksQuery(int CommunityId, Guid OwnerSub, int Page, int PageSize);

public record GetDeckByIdQuery(int CommunityId, Guid OwnerSub, int Id);

internal static class DeckSql
{
    public const string Select = @"
        SELECT d.Id, d.Name,
               (SELECT COUNT(*) FROM Cards c
                WHERE c.DeckId = d.Id AND c.CommunityId = @CommunityId AND c.OwnerSub = @OwnerSub
                  AND c.DeletedAt IS NULL)::int AS CardCount,
               (SELECT COUNT(*) FROM Cards c
                WHERE c.DeckId = d.Id AND c.CommunityId = @CommunityId AND c.OwnerSub = @OwnerSub
                  AND c.DeletedAt IS NULL AND c.DueAt <= @Now)::int AS DueCount,
               d.CreatedAt
        FROM Decks d";
}

public sealed class GetDecksHandler(ISqlUnitOfWork uow, TimeProvider timeProvider)
    : IInteractor<GetDecksQuery, PagedResult<DeckListItem>>
{
    public async Task<PagedResult<DeckListItem>> ExecuteAsync(GetDecksQuery request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var (page, pageSize, offset) = QueryPagination.Normalize(request.Page, request.PageSize);
        var parameters = new
        {
            request.CommunityId,
            request.OwnerSub,
            Now = timeProvider.GetUtcNow().UtcDateTime,
            PageSize = pageSize,
            Offset = offset
        };

        var totalCount = await uow.Connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Decks d
              WHERE d.CommunityId = @CommunityId AND d.OwnerSub = @OwnerSub AND d.DeletedAt IS NULL",
            parameters);

        var items = (await uow.Connection.QueryAsync<DeckListItem>(
            $@"{DeckSql.Select}
               WHERE d.CommunityId = @CommunityId AND d.OwnerSub = @OwnerSub AND d.DeletedAt IS NULL
               ORDER BY d.CreatedAt DESC, d.Id DESC
               LIMIT @PageSize OFFSET @Offset",
            parameters)).AsList();

        return new PagedResult<DeckListItem>(items, totalCount, page, pageSize);
    }
}

public sealed class GetDeckByIdHandler(ISqlUnitOfWork uow, TimeProvider timeProvider)
    : IInteractor<GetDeckByIdQuery, DeckListItem?>
{
    public async Task<DeckListItem?> ExecuteAsync(GetDeckByIdQuery request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        return await uow.Connection.QuerySingleOrDefaultAsync<DeckListItem>(
            $@"{DeckSql.Select}
               WHERE d.Id = @Id AND d.CommunityId = @CommunityId AND d.OwnerSub = @OwnerSub
                 AND d.DeletedAt IS NULL",
            new
            {
                request.Id,
                request.CommunityId,
                request.OwnerSub,
                Now = timeProvider.GetUtcNow().UtcDateTime
            });
    }
}
