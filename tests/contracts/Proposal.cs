#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
namespace Azesp.Data.Abstractions;

public sealed record Parameter(string Name, DbType Type, object? Value,
    ParameterDirection Direction = ParameterDirection.Input,
    int? Size = null, byte? Precision = null, byte? Scale = null,
    string? ProviderType = null);

public interface IParameterCollectionFactory {
    ParameterCollection Create();
}

public abstract class ParameterCollection : System.Collections.IEnumerable {
    public abstract void Add(Parameter parameter);
    public abstract Parameter this[int index] { get; set; }
    public abstract Parameter this[string name] { get; set; }
    public abstract System.Collections.IEnumerator GetEnumerator();
}
public sealed record Command(string CommandText, ParameterCollection? Parameters = null,
    CommandType CommandType = CommandType.StoredProcedure,
    CommandBehavior CommandBehavior = CommandBehavior.Default, int? CommandTimeout = null);
public sealed record Outcome(int? RowsAffected, IReadOnlyDictionary<string, object?> Outputs);
public interface IReader : IDisposable, IAsyncDisposable {
    DbDataReader Reader { get; }
    Outcome Complete();
    Task<Outcome> CompleteAsync(CancellationToken cancellationToken);
}
public interface ICommands {
    Outcome Execute(Command command);
    Task<Outcome> ExecuteAsync(Command command, CancellationToken cancellationToken);
    IReader OpenReader(Command command);
    Task<IReader> OpenReaderAsync(Command command, CancellationToken cancellationToken);
    DataTable GetDataTable(Command command);
    Task<DataTable> GetDataTableAsync(Command command, CancellationToken cancellationToken);
    DataSet GetDataSet(Command command);
    Task<DataSet> GetDataSetAsync(Command command, CancellationToken cancellationToken);
}
public readonly record struct SingleResult<T> {
    public bool HasRow { get; }
    public T? Value { get; }
    private SingleResult(T value) {
        HasRow = true;
        Value = value;
    }
    public static SingleResult<T> Absent => default;
    public static SingleResult<T> Present(T value) => new(value);
}
public interface IQuery : ICommands {
    IReadOnlyList<T> Get<T>(Command command, Func<DbDataReader,T> map);
    Task<IReadOnlyList<T>> GetAsync<T>(Command command, Func<DbDataReader,T> map,
        CancellationToken cancellationToken);
    SingleResult<T> GetOne<T>(Command command, Func<DbDataReader,T> map);
    Task<SingleResult<T>> GetOneAsync<T>(Command command, Func<DbDataReader,T> map,
        CancellationToken cancellationToken);
}
public interface ISession : IQuery, IDisposable, IAsyncDisposable {
    void Begin(IsolationLevel isolation);
    Task BeginAsync(IsolationLevel isolation, CancellationToken cancellationToken);
    void Commit();
    Task CommitAsync(CancellationToken cancellationToken);
    void Rollback();
    Task RollbackAsync(CancellationToken cancellationToken);
}
public interface IDataSource : IQuery {
    ISession OpenSession();
    Task<ISession> OpenSessionAsync(CancellationToken cancellationToken);
    void WithConnection(Action<DbConnection> action);
    Task WithConnectionAsync(Func<DbConnection,CancellationToken,Task> action,
        CancellationToken cancellationToken);
    Outcome Execute(DbConnection connection, Command command, DbTransaction? transaction = null);
    Task<Outcome> ExecuteAsync(DbConnection connection, Command command,
        CancellationToken cancellationToken, DbTransaction? transaction = null);
}
public interface IDataSourceFactory {
    IDataSource Create();
    IDataSource Create(string connectionName);
    IQuery CreateQuery(string connectionName);
}
