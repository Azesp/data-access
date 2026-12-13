using System.Data;
using System.Data.Common;
using Azesp.Data.Abstractions;

namespace Azesp.DataAccess;

public static class Query
{
    // The caller owns the source. Only use application-defined command text.
    public static async Task<SingleResult<T>> GetOneAsync<T>(
        DbDataSource source, string commandText, Action<DbCommand> bind,
        Func<DbDataReader, T> map, CancellationToken cancellationToken,
        CommandType commandType = CommandType.StoredProcedure)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = await source.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        command.CommandType = commandType;
        bind(command);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await ReadOneAsync(reader, map, cancellationToken);
    }

    // A caller-supplied reader remains owned by its caller.
    public static async Task<SingleResult<T>> ReadOneAsync<T>(
        DbDataReader reader, Func<DbDataReader, T> map, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!await reader.ReadAsync(cancellationToken)) return SingleResult<T>.Absent;
        T value = map(reader);
        if (await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("Expected at most one row.");
        return SingleResult<T>.Present(value);
    }
}
