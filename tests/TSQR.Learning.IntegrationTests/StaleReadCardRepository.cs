using Npgsql;
using TSQR.Learning.Domain;
using TSQR.Learning.Domain.Aggregates.CardAggregate;
using TSQR.Learning.Infrastructure.Dapper.Repositories;

namespace TSQR.Learning.IntegrationTests;

public sealed class StaleReadCardRepository(CardRepository inner, string connectionString)
    : IRepository<Card, CardId>
{
    public IUnitOfWork UnitOfWork => inner.UnitOfWork;

    public async Task<Card?> GetByIdAsync(CardId id, CancellationToken cancellationToken = default)
    {
        var card = await inner.GetByIdAsync(id, cancellationToken);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("UPDATE Cards SET Cue = Cue WHERE Id = @Id", connection);
        command.Parameters.AddWithValue("Id", id.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);

        return card;
    }

    public Task AddAsync(Card entity, CancellationToken cancellationToken = default) =>
        inner.AddAsync(entity, cancellationToken);

    public void Update(Card entity) => inner.Update(entity);

    public void Delete(Card entity) => inner.Delete(entity);
}
