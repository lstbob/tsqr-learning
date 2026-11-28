namespace TSQR.Learning.Infrastructure.Dapper.Repositories;

public sealed class DeckRepository(ISqlUnitOfWork uow) : IRepository<Deck, DeckId>
{
    private const string DeletedBy = "system";

    public IUnitOfWork UnitOfWork => uow;

    public async Task<Deck?> GetByIdAsync(DeckId id, CancellationToken cancellationToken = default)
    {
        var row = await uow.Connection.QuerySingleOrDefaultAsync<DeckRow>(
            @"SELECT Id, CommunityId, OwnerSub, Name, CreatedAt, xmin::text::bigint AS RowVersion
              FROM Decks
              WHERE Id = @Id AND DeletedAt IS NULL",
            new { Id = id.Value });

        return row is null
            ? null
            : Deck.Rehydrate(new DeckId(row.Id), row.CommunityId, row.OwnerSub, row.Name, row.CreatedAt, row.RowVersion);
    }

    public async Task AddAsync(Deck entity, CancellationToken cancellationToken = default)
    {
        var id = await uow.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO Decks (CommunityId, OwnerSub, Name, CreatedAt)
              VALUES (@CommunityId, @OwnerSub, @Name, @CreatedAt)
              RETURNING Id",
            new { entity.CommunityId, entity.OwnerSub, entity.Name, entity.CreatedAt });

        entity.SetAssignedId(new DeckId(id));
        entity.SetRowVersion(uow.Connection.ExecuteScalar<long>(
            "SELECT xmin::text::bigint FROM Decks WHERE Id = @Id",
            new { Id = id }));
        entity.MarkCreated();
    }

    public void Update(Deck entity)
    {
        var newRowVersion = uow.Connection.ExecuteScalar<long>(
            @"UPDATE Decks SET Name = @Name
              WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion
              RETURNING xmin::text::bigint",
            new { Id = entity.Id.Value, entity.Name, entity.RowVersion });

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException("Decks");

        entity.SetRowVersion(newRowVersion);
    }

    public void Delete(Deck entity)
    {
        var affected = uow.Connection.Execute(
            @"UPDATE Decks SET DeletedAt = NOW(), DeletedBy = @DeletedBy
              WHERE Id = @Id AND DeletedAt IS NULL AND xmin::text::bigint = @RowVersion",
            new { Id = entity.Id.Value, entity.RowVersion, DeletedBy });

        if (affected == 0)
            throw new ConcurrencyConflictException("Decks");
    }

    private sealed record DeckRow(
        int Id,
        int CommunityId,
        Guid OwnerSub,
        string Name,
        DateTime CreatedAt,
        long RowVersion);
}
