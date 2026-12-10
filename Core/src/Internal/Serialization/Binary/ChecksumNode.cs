namespace BlueHeighliner.Comlink;

/// <summary>A checksum of everything before it.</summary>
internal sealed class ChecksumNode<T, TValue>(string name, BinaryChecksum<TValue> compute, ByteEndianness endianness) : Node<T>(name)
    where TValue : unmanaged, System.Numerics.IBinaryInteger<TValue>
{
    private readonly IntegerCodec<TValue> codec = new(endianness);

    /// <inheritdoc />
    public override int? FixedSize => codec.FixedSize;

    /// <inheritdoc />
    protected override string Kind => "checksum";

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys) => codec.FixedSize.GetValueOrDefault();

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys) => position + codec.WriteMeasured(compute(output[..position]), output[position..]);

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        TValue expected = compute(input[..position]);
        ReadOnlySpan<byte> bytes = Take(input, ref position, codec.FixedSize.GetValueOrDefault());
        TValue found = codec.Read(ref bytes);
        if (found != expected)
        {
            throw new InvalidDataException($"The checksum is {found}, but the data gives {expected}.");
        }
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys) => Take(input, ref position, codec.FixedSize.GetValueOrDefault());
}
