using Azesp.Data.Abstractions;

public static class Invalid {
    public static void InvalidResult() {
        _ = new SingleResult<int>(false, 42);
        _ = SingleResult<int>.Absent with { Value = 42 };
        _ = SingleResult<int>.Present(null);
    }

    public static void MissingToken(IDataSource source) {
        _ = source.OpenSessionAsync();
    }

    public static void WrongTransaction(IDataSource source, System.Data.Common.DbConnection connection) {
        _ = source.Execute(connection, new Command("app.save"), connection);
    }

    public static void WrongKey(ParameterCollection args) {
        _ = args[1.5];
    }
}
