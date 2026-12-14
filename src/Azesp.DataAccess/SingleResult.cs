namespace Azesp.Data.Abstractions;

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
