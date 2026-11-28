using Dapper;
using TSQR.Learning.Infrastructure.Dapper;
using TSQR.Learning.WebApi.Controllers.Dtos;

namespace TSQR.Learning.WebApi.Queries;

public record RevealCardQuery(int CommunityId, Guid OwnerSub, int CardId, string? GivenAnswer);

public sealed class RevealCardHandler(ISqlUnitOfWork uow)
    : IInteractor<RevealCardQuery, Result<RevealResponse>>
{
    public async Task<Result<RevealResponse>> ExecuteAsync(RevealCardQuery request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.GivenAnswer))
            return new ValidationError("AttemptRequired", "Type an answer before you see the expected answer.");

        var expected = await uow.Connection.QuerySingleOrDefaultAsync<string>(
            @"SELECT c.ExpectedAnswer
              FROM Cards c
              WHERE c.Id = @CardId AND c.CommunityId = @CommunityId AND c.OwnerSub = @OwnerSub
                AND c.DeletedAt IS NULL",
            new { request.CardId, request.CommunityId, request.OwnerSub });

        if (expected is null)
            return new NotFoundError("CardNotFound", "Card not found.");

        return new RevealResponse(expected);
    }
}
