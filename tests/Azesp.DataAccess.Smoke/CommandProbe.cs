using Azesp.DataAccess;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Collections;

internal static class CommandProbe
{
    public static async Task RunAsync()
    {
        foreach (var mode in new[] { "stored", "text", "bind", "execute", "map", "cancel" })
        {
            using var cancellation = new CancellationTokenSource();
            await using var source = new Source(mode, cancellation);
            var command = source.Connection.Command;
            var token = cancellation.Token;
            void Bind(DbCommand cmd)
            {
                if (mode == "bind") throw new ProbeFailure();
                var parameter = cmd.CreateParameter();
                parameter.ParameterName = "@id";
                parameter.DbType = DbType.Int32;
                parameter.Value = 42;
                cmd.Parameters.Add(parameter);
            }
            string Map(DbDataReader row) => mode == "map" ? throw new ProbeFailure() : row.GetString(0);
            try
            {
                var result = mode == "text"
                    ? await Query.GetOneAsync(source, "select @id", Bind, Map, token, CommandType.Text)
                    : await Query.GetOneAsync(source, "GetProduct", Bind, Map, token);
                if (mode is not ("stored" or "text") || !result.HasRow || result.Value != "Tea")
                    throw new Exception("Unexpected query outcome");
            }
            catch (ProbeFailure) when (mode is "bind" or "execute" or "map") { }
            catch (OperationCanceledException ex) when (mode == "cancel" && token.IsCancellationRequested && ex.CancellationToken == token) { }

            if (!source.Connection.Released || !command.Released || command.Executed != (mode != "bind") ||
                (mode is "stored" or "text" or "map" ? command.Reader?.IsClosed != true : command.Reader != null))
                throw new Exception($"Resource lifetime mismatch in {mode}");
        }
    }

    private sealed class ProbeFailure : Exception { }

    private sealed class Source(string mode, CancellationTokenSource cancellation) : DbDataSource
    {
        public Connection Connection { get; } = new(mode, cancellation);
        public override string ConnectionString => "";
        protected override DbConnection CreateDbConnection() => Connection;
    }

    private sealed class Connection(string mode, CancellationTokenSource cancellation) : DbConnection
    {
        public Command Command { get; } = new(mode, cancellation);
        public bool Released { get; private set; }
        public override ValueTask DisposeAsync() { Released = true; return default; }
        public override void Open() { }
        public override void Close() { }
        public override ConnectionState State => ConnectionState.Open;
        [AllowNull] public override string ConnectionString { get; set; } = "";
        public override string Database => "";
        public override string DataSource => "";
        public override string ServerVersion => "";
        protected override DbCommand CreateDbCommand() => Command;
        public override void ChangeDatabase(string name) => throw new NotSupportedException();
        protected override DbTransaction BeginDbTransaction(IsolationLevel level) => throw new NotSupportedException();
    }

    private sealed class Command(string mode, CancellationTokenSource cancellation) : DbCommand
    {
        public bool Released { get; private set; }
        public bool Executed { get; private set; }
        public DbDataReader? Reader { get; private set; }
        public override ValueTask DisposeAsync() { Released = true; return default; }
        protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken token)
        {
            Executed = true;
            if (token != cancellation.Token || Parameters.Count != 1 ||
                Parameters[0] is not { ParameterName: "@id", DbType: DbType.Int32, Value: 42 } ||
                (CommandText, CommandType) != (mode == "text" ? ("select @id", CommandType.Text) : ("GetProduct", CommandType.StoredProcedure)))
                throw new Exception("Incorrect execution arguments");
            if (mode == "execute") throw new ProbeFailure();
            if (mode == "cancel")
            {
                await Task.Yield();
                cancellation.Cancel();
                token.ThrowIfCancellationRequested();
            }
            var table = new DataTable();
            table.Columns.Add("Product");
            table.Rows.Add("Tea");
            return Reader = table.CreateDataReader();
        }
        [AllowNull] public override string CommandText { get; set; } = "";
        public override CommandType CommandType { get; set; }
        public override int CommandTimeout { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; }
        protected override DbTransaction? DbTransaction { get; set; }
        protected override DbParameterCollection DbParameterCollection { get; } = new Arguments();
        protected override DbParameter CreateDbParameter() => new Argument();
        public override void Prepare() => throw new NotSupportedException();
        public override void Cancel() => throw new NotSupportedException();
        public override int ExecuteNonQuery() => throw new NotSupportedException();
        public override object ExecuteScalar() => throw new NotSupportedException();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new NotSupportedException();
    }

    private sealed class Argument : DbParameter
    {
        public override DbType DbType { get; set; }
        public override ParameterDirection Direction { get; set; }
        public override bool IsNullable { get; set; }
        [AllowNull] public override string ParameterName { get; set; } = "";
        [AllowNull] public override string SourceColumn { get; set; } = "";
        public override bool SourceColumnNullMapping { get; set; }
        public override object? Value { get; set; }
        public override int Size { get; set; }
        public override void ResetDbType() => throw new NotSupportedException();
    }

    private sealed class Arguments : DbParameterCollection
    {
        private readonly List<DbParameter> values = [];
        public override int Count => values.Count;
        public override object SyncRoot => values;
        public override int Add(object value) { values.Add((DbParameter)value); return Count - 1; }
        protected override DbParameter GetParameter(int index) => values[index];
        public override IEnumerator GetEnumerator() => values.GetEnumerator();
        public override void Clear() => values.Clear();
        public override int IndexOf(string name) => values.FindIndex(x => x.ParameterName == name);
        public override int IndexOf(object value) => values.IndexOf((DbParameter)value);
        public override bool Contains(string name) => IndexOf(name) >= 0;
        public override bool Contains(object value) => IndexOf(value) >= 0;
        protected override DbParameter GetParameter(string name) => values[IndexOf(name)];
        protected override void SetParameter(int index, DbParameter value) => values[index] = value;
        protected override void SetParameter(string name, DbParameter value) => values[IndexOf(name)] = value;
        public override void AddRange(Array array) => values.AddRange(array.Cast<DbParameter>());
        public override void CopyTo(Array array, int index) => ((ICollection)values).CopyTo(array, index);
        public override void Insert(int index, object value) => values.Insert(index, (DbParameter)value);
        public override void Remove(object value) => values.Remove((DbParameter)value);
        public override void RemoveAt(int index) => values.RemoveAt(index);
        public override void RemoveAt(string name) => values.RemoveAt(IndexOf(name));
    }
}
