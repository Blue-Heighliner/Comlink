namespace BlueHeighliner.Comlink;

/// <summary>Text as it is.</summary>
internal sealed class StringContent(Encoding encoding, bool lossy) : TextContent<string?>(encoding, lossy)
{
    /// <inheritdoc />
    public override int Count(string? value, int? width, char? pad, char? empty, byte? terminator) => Check(value, pad, empty, terminator);

    /// <inheritdoc />
    public override int Encode(string? value, int? width, Span<byte> destination) => Encoding.GetBytes(value, destination);

    /// <inheritdoc />
    public override string? Decode(ReadOnlySpan<byte> content) => Encoding.GetString(content);
}
