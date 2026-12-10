namespace BlueHeighliner.Comlink;

/// <summary>Bytes that are always the same.</summary>
internal sealed class ConstantNode<T>(string name, byte[] bytes) : FixedNode<T>(name, bytes.Length)
{
    /// <inheritdoc />
    protected override string Kind => $"constant {Convert.ToHexString(bytes)}";

    /// <inheritdoc />
    public override void WriteField(T value, Span<byte> field, Span<long> keys) => bytes.CopyTo(field);

    /// <inheritdoc />
    public override void ReadField(T target, ReadOnlySpan<byte> field, Span<long> keys)
    {
        if (!field.SequenceEqual(bytes))
        {
            throw new InvalidDataException($"{Convert.ToHexString(field)} was found where {Convert.ToHexString(bytes)} belongs.");
        }
    }
}
