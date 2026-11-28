namespace TSQR.Learning.Infrastructure.Dapper;

public sealed class DapperUnitOfWork(string connectionString) : ISqlUnitOfWork, IDisposable
{
    private readonly NpgsqlConnection _connection = new(connectionString);
    private IDbTransaction? _transaction;
    private DapperConnection? _connectionAdapter;
    private bool _disposed;

    public ISqlConnection Connection
    {
        get
        {
            EnsureTransaction();
            return _connectionAdapter!;
        }
    }

    private void EnsureTransaction()
    {
        if (_transaction is not null) return;
        if (_connection.State != ConnectionState.Open)
            _connection.Open();
        _transaction = _connection.BeginTransaction();
        _connectionAdapter = new DapperConnection(_connection, _transaction);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_transaction is null)
            return Task.CompletedTask;

        // A failed commit cannot be retried safely here: the commands were
        // already executed against the transaction that was rolled back.
        // Surface the failure instead of committing a new, empty transaction.
        _transaction.Commit();
        _transaction.Dispose();
        _transaction = null;
        _connectionAdapter = new DapperConnection(_connection, null);

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_transaction is not null)
            {
                try { _transaction.Rollback(); } catch { }
                _transaction.Dispose();
            }
            _connection.Dispose();
            _disposed = true;
        }
    }
}
