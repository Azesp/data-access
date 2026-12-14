# Azesp data-access
Provider-neutral native ADO.NET access for SQL Server and PostgreSQL.

## Read deployed relational data through a loopback catalog API

Build with `dotnet build Azesp.DataAccess.sln -c Release`. Start
`dotnet samples/Catalog.Api/bin/Release/net10.0/Catalog.Api.dll WORKSPACE/catalog.xml`.
Use the printed loopback origin to GET /products/{public-guid}. The sample
loads the disconnected DbOps snapshot once at startup. Restart after applying
new migrations. Only public ID and name leave the API. No authentication or
public binding is intended. Use synthetic inputs only.

The reusable single-row reader consumes a caller-owned DbDataReader and
preserves absent versus present-null semantics from the existing contract.
The optional DbDataSource adapter owns its connection, command and reader.
Bind values using provider parameters, never interpolate user input. No SQL
provider has been executed or accepted. The full proposed IDataSource surface
remains separate.

Run `DOTNET_ROOT=/path/to/sdk bash samples/catalog-e2e.sh` after the Release
build. This isolated Linux smoke test uses Python 3 and the installed .NET 10
SDK. It starts Kestrel with a temporary Catalog XML containing a Products
row with PublicId and Name. It checks the exact JSON fields, 200 and 404
responses, rejects DTDs and prints a JSON summary. The separate DbOps and
TestOps implementations are under review. Their integration is not a
prerequisite for this test or an accepted provider delivery.
