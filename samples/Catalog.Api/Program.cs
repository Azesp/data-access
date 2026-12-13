using System.Data;
using System.Globalization;
using System.Net;
using System.Xml;
using Azesp.DataAccess;

if (args is not [var path])
{
    Console.Error.WriteLine("Usage: Catalog.Api <catalog.xml>");
    return 2;
}

using var store = new DataSet("Catalog") { Locale = CultureInfo.InvariantCulture };
var products = store.Tables.Add("Products");
products.PrimaryKey = [products.Columns.Add("PublicId", typeof(Guid))];
products.Columns.Add("Name").AllowDBNull = false;
try
{
    using var file = File.OpenRead(path);
    using var xml = XmlReader.Create(file, new XmlReaderSettings
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = 16_000_000
    });
    store.ReadXml(xml, XmlReadMode.IgnoreSchema);
    if (products.Rows.Count == 0) throw new InvalidDataException();
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or DataException
                               or XmlException or FormatException or InvalidDataException)
{
    Console.Error.WriteLine("Invalid or unavailable catalog.");
    return 1;
}

var builder = WebApplication.CreateSlimBuilder();
builder.Configuration.Sources.Clear();
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
await using var app = builder.Build();
app.MapGet("/products/{id:guid}", async (Guid id, CancellationToken token) =>
{
    var row = products.Rows.Find(id);
    if (row is null) return Results.NotFound();
    using var selected = products.Clone();
    selected.ImportRow(row);
    await using var reader = selected.CreateDataReader();
    var result = await Query.ReadOneAsync(reader,
        r => new Product(r.GetGuid(0), r.GetString(1)), token);
    return result.HasRow ? Results.Ok(result.Value) : Results.NotFound();
});
await app.StartAsync();
Console.WriteLine(app.Urls.Single());
await app.WaitForShutdownAsync();
return 0;

internal sealed record Product(Guid Id, string Name);
