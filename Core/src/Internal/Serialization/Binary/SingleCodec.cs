namespace BlueHeighliner.Comlink;

/// <summary>A <see cref="Single"/> as its IEEE 754 bits.</summary>
internal sealed class SingleCodec(ByteEndianness endianness) : ScalarCodec<float>(4)
{
    private readonly bool big = endianness is ByteEndianness.Big or ByteEndianness.Little
        ? endianness is ByteEndianness.Big
        : throw new ArgumentOutOfRangeException(nameof(endianness), endianness, "The byte order is not known.");

    /// <inheritdoc />
    public override void Encode(float value, Span<byte> field)
    {
        if (big)
        {
            BinaryPrimitives.WriteSingleBigEndian(field, value);
        }
        else
        {
            BinaryPrimitives.WriteSingleLittleEndian(field, value);
        }
    }

    /// <inheritdoc />
    public override float Decode(ReadOnlySpan<byte> field) => big ? BinaryPrimitives.ReadSingleBigEndian(field) : BinaryPrimitives.ReadSingleLittleEndian(field);
}
