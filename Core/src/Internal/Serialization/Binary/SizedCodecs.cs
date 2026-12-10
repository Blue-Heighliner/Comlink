namespace BlueHeighliner.Comlink;

/// <summary>Makes the codecs of text values.</summary>
internal static class SizedCodecs
{
    /// <summary>Text.</summary>
    public static SizedCodec<string?> Text(BinarySize size, char pad, char? empty, Encoding encoding, ByteEndianness endianness, bool lossy)
        => new(new StringContent(encoding, lossy), size, pad, empty, endianness);

    /// <summary>A number as text.</summary>
    public static SizedCodec<int?> Number(BinarySize size, char? empty, Encoding encoding, ByteEndianness endianness)
    {
        if (size.Kind is BinarySizeKind.Fixed or BinarySizeKind.Field)
        {
            // Zero fill needs digits of one byte each.
            BufferWriterExtensions.SingleByte('0', encoding, nameof(encoding));
        }

        return new(new NumberContent(encoding), size, null, empty, endianness);
    }

    /// <summary>A date as text.</summary>
    public static SizedCodec<DateTime?> Date(string format, BinarySize? size, char pad, char? empty, bool includeTimezone, Encoding encoding, ByteEndianness endianness, bool lossy)
    {
        DateContent content = new(format, includeTimezone, encoding, lossy);

        // A date whose length the format gives fills its field, so there is no padding to add or to take off.
        return new(content, size ?? SpanReaderExtensions.DateLength(format, includeTimezone, encoding), size is null ? null : pad, empty, endianness);
    }
}
