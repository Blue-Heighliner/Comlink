namespace BlueHeighliner.Comlink;

/// <summary>A <see cref="Double"/> as its IEEE 754 bits.</summary>
internal sealed class DoubleCodec(ByteEndianness endianness) : ScalarCodec<double>(8)
{
    private readonly bool big = endianness is ByteEndianness.Big or ByteEndianness.Little
        ? endianness is ByteEndianness.Big
        : throw new ArgumentOutOfRangeException(nameof(endianness), endianness, "The byte order is not known.");

    /// <inheritdoc />
    public override void Encode(double value, Span<byte> field)
    {
        if (big)
        {
            BinaryPrimitives.WriteDoubleBigEndian(field, value);
        }
        else
        {
            BinaryPrimitives.WriteDoubleLittleEndian(field, value);
        }
    }

    /// <inheritdoc />
    public override double Decode(ReadOnlySpan<byte> field) => big ? BinaryPrimitives.ReadDoubleBigEndian(field) : BinaryPrimitives.ReadDoubleLittleEndian(field);
}
