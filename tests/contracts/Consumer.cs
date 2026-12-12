using Azesp.Data.Abstractions;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
public static class Consumer {
    public static async Task<Outcome> Read(IDataSourceFactory factory, ParameterCollection args, CancellationToken ct) {
        args.Add(new Parameter("id", DbType.Int32, 1));
        args[0] = args["id"] with { Value = 2 };
        await using var session = await factory.Create("pg").OpenSessionAsync(ct);
        await session.BeginAsync(IsolationLevel.ReadCommitted, ct);
        await using var handle = await session.OpenReaderAsync(new Command("select $1", args, CommandType.Text), ct);
        while (await handle.Reader.ReadAsync(ct)) _ = handle.Reader.GetInt32(0);
        var result = await handle.CompleteAsync(ct);
        await session.RollbackAsync(ct);
        return result;
    }
    public static Outcome Run(IDataSourceFactory factory, ParameterCollection args) =>
        factory.Create("sql").Execute(new Command("dbo.Save", args));
}

public static class Compatibility {
    public static async Task Borrow(IDataSource source, System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction, CancellationToken ct) {
        var command = new Command("dbo.Save", CommandTimeout: 30);
        _ = source.Execute(connection, command, transaction);
        _ = await source.ExecuteAsync(connection, command, ct, transaction);
    }

    public static async Task Query(IDataSourceFactory factory, CancellationToken ct) {
        IQuery query = factory.CreateQuery("pg");
        var command = new Command("select * from app.read_orders()", CommandType: CommandType.Text);
        _ = query.Get(command, row => row.GetInt32(0));
        SingleResult<string> result = await query.GetOneAsync(command, row => row.GetString(0), ct);
        _ = result.HasRow;
        SingleResult<int> number = query.GetOne(command, row => row.GetInt32(0));
        _ = number.Value;
        SingleResult<int?> nullable = query.GetOne<int?>(command,
            row => row.IsDBNull(0) ? null : row.GetInt32(0));
        _ = nullable is { HasRow: true, Value: null };
    }

    public static ParameterCollection Named(IParameterCollectionFactory factory) {
        var inputs = factory.Create();
        inputs.Add(new Parameter("name", DbType.String, null, Size: 64));
        return inputs;
    }

    public static T Parameters<T>() where T : ParameterCollection, new() => new T {
        new Parameter("id", DbType.Int32, 0),
        new Parameter("name", DbType.String, null, Size: 64),
        new Parameter("total", DbType.Decimal, null, ParameterDirection.Output, Precision: 12, Scale: 2)
    };
}
