using System.Data;
using Azesp.DataAccess;

using var table = new DataTable();
table.Columns.Add("Value");
using var empty = table.CreateDataReader();
if ((await Query.ReadOneAsync(empty, r => r.GetString(0), default)).HasRow)
    throw new Exception("Expected no row");
table.Rows.Add(DBNull.Value);
using var one = table.CreateDataReader();
var result = await Query.ReadOneAsync(one, r => r.IsDBNull(0) ? null : r.GetString(0), default);
if (!result.HasRow || result.Value is not null || one.IsClosed)
    throw new Exception("Null result or ownership lost");
table.Rows.Add("Second");
using var two = table.CreateDataReader();
try
{
    await Query.ReadOneAsync(two, r => r.GetValue(0), default);
    throw new Exception("Duplicate accepted");
}
catch (InvalidOperationException) { }
using var cancelled = table.CreateDataReader();
try
{
    await Query.ReadOneAsync(cancelled, r => r.GetValue(0), new CancellationToken(true));
    throw new Exception("Cancellation ignored");
}
catch (OperationCanceledException) { }

await CommandProbe.RunAsync();
