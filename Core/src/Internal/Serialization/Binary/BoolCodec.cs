namespace BlueHeighliner.Comlink;

/// <summary>A boolean as one byte, 1 or 0.</summary>
internal sealed class BoolCodec() : ScalarCodec<bool>(1)
{
    /// <inheritdoc />
    public override void Encode(bool value, Span<byte> field) => field[0] = value ? (byte)1 : (byte)0;

    /// <inheritdoc />
    public override bool Decode(ReadOnlySpan<byte> field)
        => field[0] is 0 or 1 ? field[0] is 1 : throw new InvalidDataException($"{field[0]} is not a boolean.");
}
