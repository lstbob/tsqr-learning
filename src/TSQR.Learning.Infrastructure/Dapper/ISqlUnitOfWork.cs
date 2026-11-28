namespace TSQR.Learning.Infrastructure.Dapper;

public interface ISqlUnitOfWork : IUnitOfWork
{
    ISqlConnection Connection { get; }
}
