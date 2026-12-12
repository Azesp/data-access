// Test doubles only. No provider access.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Azesp.Data.Abstractions;

sealed class ArgumentFactory : IParameterCollectionFactory {
    public ParameterCollection Create() => new Arguments();
}

sealed class Arguments : ParameterCollection {
    readonly List<Parameter> items = new();
    int Find(string name) => items.FindIndex(p => StringComparer.OrdinalIgnoreCase.Equals(p.Name, name));
    public override void Add(Parameter parameter) {
        if (Find(parameter.Name) >= 0) throw new ArgumentException();
        items.Add(parameter);
    }
    public override Parameter this[int index] {
        get => items[index];
        set {
            int existing = Find(value.Name);
            if (existing >= 0 && existing != index) throw new ArgumentException();
            items[index] = value;
        }
    }
    int Required(string name) {
        int index = Find(name);
        return index >= 0 ? index : throw new KeyNotFoundException();
    }
    public override Parameter this[string name] {
        get => this[Required(name)];
        set => this[Required(name)] = value;
    }
    public override IEnumerator GetEnumerator() => items.GetEnumerator();
    public Parameter[] Snapshot() => items.Select(p => p with {
        Value = p.Value switch {
            byte[] bytes => bytes.ToArray(),
            null or int or string or decimal => p.Value,
            _ => throw new NotSupportedException()
        }
    }).ToArray();
}

sealed class Handle(byte[] output) : IReader {
    public DbDataReader Reader { get; } = new DataTable().CreateDataReader();
    public Outcome Complete() {
        if (Reader.IsClosed) throw new InvalidOperationException();
        Reader.Dispose();
        return new Outcome(null, new Dictionary<string, object?> {
            ["output"] = output.ToArray()
        }.AsReadOnly());
    }
    public Task<Outcome> CompleteAsync(CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Complete());
    }
    public void Dispose() => Reader.Dispose();
    public ValueTask DisposeAsync() => Reader.DisposeAsync();
}

sealed class Borrowed : IDisposable {
    public bool Disposed { get; private set; }
    public void Dispose() => Disposed = true;
    public void Execute(Borrowed transactionOwner, Action operation) {
        if (Disposed || !ReferenceEquals(this, transactionOwner)) throw new InvalidOperationException();
        operation();
    }
}

static class Semantics {
    static void Check(bool ok) {
        if (!ok) throw new Exception("Contract assertion failed");
    }
    static void Reject<T>(Action operation) where T : Exception {
        try { operation(); }
        catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}");
    }
    static SingleResult<T> One<T>(params T[] rows) => rows.Length switch {
        0 => SingleResult<T>.Absent,
        1 => SingleResult<T>.Present(rows[0]),
        _ => throw new InvalidOperationException()
    };

    public static async Task Main() {
        Check(One<int>() is { HasRow: false, Value: 0 });
        Check(One(0) is { HasRow: true, Value: 0 });
        Check(One<int?>() is { HasRow: false, Value: null });
        Check(One<int?>((int?)null) is { HasRow: true, Value: null });
        Check(One<int?>(0) is { HasRow: true, Value: 0 });
        var factory = new ArgumentFactory();
        var inputs = Compatibility.Named(factory);
        Check(inputs["NAME"].Size == 64);
        Reject<KeyNotFoundException>(() => _ = factory.Create()["name"]);
        Check(One<string?>((string?)null) is { HasRow: true, Value: null });
        Reject<InvalidOperationException>(() => One(0, 0));

        var args = Compatibility.Parameters<Arguments>();
        byte[] bytes = { 1 };
        args[0] = new Parameter("binary", DbType.Binary, bytes);
        Reject<KeyNotFoundException>(() => _ = args["id"]);
        Reject<ArgumentException>(() => args.Add(args[0] with { Name = "BINARY" }));
        Reject<ArgumentException>(() => args["binary"] = args[1]);
        Check(args["BINARY"] == args[0]);
        var snapshot = args.Snapshot();
        bytes[0] = 2;
        Check(((byte[])snapshot[0].Value!)[0] == 1);
        args[0] = args[0] with { Value = new List<int>() };
        Reject<NotSupportedException>(() => args.Snapshot());

        await using var reader = new Handle(bytes);
        var outcome = await reader.CompleteAsync(CancellationToken.None);
        bytes[0] = 3;
        Check(reader.Reader.IsClosed && ((byte[])outcome.Outputs["output"]!)[0] == 2);
        Reject<InvalidOperationException>(() => reader.Complete());
        await using var abandoned = new Handle(bytes);
        Reject<OperationCanceledException>(() => abandoned.CompleteAsync(new CancellationToken(true)));
        await abandoned.DisposeAsync();
        Reject<InvalidOperationException>(() => abandoned.Complete());

        using var first = new Borrowed();
        using var second = new Borrowed();
        bool ran = false;
        Reject<InvalidOperationException>(() => first.Execute(second, () => ran = true));
        Check(!ran);
        Reject<OperationCanceledException>(() => first.Execute(first, () => throw new OperationCanceledException()));
        first.Execute(first, () => ran = true);
        Check(ran && !first.Disposed && !second.Disposed);
        Console.WriteLine("Cardinality, parameter snapshots, reader and borrowed ownership checks passed.");
    }
}
