namespace BlueHeighliner.Comlink;

/// <summary>A <see cref="Half"/> as its IEEE 754 bits.</summary>
internal sealed class HalfCodec(ByteEndianness endianness) : ScalarCodec<Half>(2)
{
    private readonly bool big = endianness is ByteEndianness.Big or ByteEndianness.Little
        ? endianness is ByteEndianness.Big
        : throw new ArgumentOutOfRangeException(nameof(endianness), endianness, "The byte order is not known.");

    /// <inheritdoc />
    public override void Encode(Half value, Span<byte> field)
    {
        if (big)
        {
            BinaryPrimitives.WriteHalfBigEndian(field, value);
        }
        else
        {
            BinaryPrimitives.WriteHalfLittleEndian(field, value);
        }
    }

    /// <inheritdoc />
    public override Half Decode(ReadOnlySpan<byte> field) => big ? BinaryPrimitives.ReadHalfBigEndian(field) : BinaryPrimitives.ReadHalfLittleEndian(field);
}
