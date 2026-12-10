namespace BlueHeighliner.Comlink;

/// <summary>Bytes with no meaning.</summary>
internal sealed class ReservedNode<T>(string name, int size) : FixedNode<T>(name, size)
{
    /// <inheritdoc />
    protected override string Kind => "reserved";

    /// <inheritdoc />
    public override void WriteField(T value, Span<byte> field, Span<long> keys) => field.Clear();

    /// <inheritdoc />
    public override void ReadField(T target, ReadOnlySpan<byte> field, Span<long> keys)
    {
    }
}
