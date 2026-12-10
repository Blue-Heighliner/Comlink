namespace BlueHeighliner.Comlink;

/// <summary>An integer of any width.</summary>
/// <typeparam name="TValue">The integer type.</typeparam>
internal sealed class IntegerCodec<TValue>(ByteEndianness endianness) : ScalarCodec<TValue>(TValue.Zero.GetByteCount())
    where TValue : System.Numerics.IBinaryInteger<TValue>
{
    private readonly bool big = endianness is ByteEndianness.Big or ByteEndianness.Little
        ? endianness is ByteEndianness.Big
        : throw new ArgumentOutOfRangeException(nameof(endianness), endianness, "The byte order is not known.");

    // Zero minus one wraps to the largest value for an unsigned type and stays negative for a signed one.
    private readonly bool unsigned = TValue.IsPositive(unchecked(TValue.Zero - TValue.One));

    /// <inheritdoc />
    public override void Encode(TValue value, Span<byte> field)
    {
        // The Try forms are the type's own; the others are default interface methods, which box the number.
        if (big)
        {
            value.TryWriteBigEndian(field, out _);
        }
        else
        {
            value.TryWriteLittleEndian(field, out _);
        }
    }

    /// <inheritdoc />
    public override TValue Decode(ReadOnlySpan<byte> field) => big ? TValue.ReadBigEndian(field, unsigned) : TValue.ReadLittleEndian(field, unsigned);
}
