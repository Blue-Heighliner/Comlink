namespace BlueHeighliner.Comlink;

/// <summary>The text of a value, apart from how long the room for it is.</summary>
/// <typeparam name="TValue">The type of the value, whose default is no value.</typeparam>
internal abstract class TextContent<TValue>
{
    /// <summary>Makes the content of a text in an encoding.</summary>
    /// <param name="encoding">The encoding.</param>
    /// <param name="lossy">Whether text that will not read back as it is may be written.</param>
    protected TextContent(Encoding encoding, bool lossy)
    {
        Lossy = lossy;
        Encoding = lossy ? encoding : (Encoding)encoding.Clone();
        if (!lossy)
        {
            Encoding.EncoderFallback = EncoderFallback.ExceptionFallback;
            Encoding.DecoderFallback = DecoderFallback.ExceptionFallback;
        }
    }

    /// <summary>The encoding, which refuses what it cannot represent unless lossy.</summary>
    public Encoding Encoding { get; }

    /// <summary>Whether text that will not read back as it is may be written.</summary>
    protected bool Lossy { get; }

    /// <summary>Checks the value and counts the bytes of its text.</summary>
    /// <param name="value">The value.</param>
    /// <param name="width">The size of the field when it is fixed.</param>
    /// <param name="pad">The pad character when the field is fixed.</param>
    /// <param name="empty">The character of an empty field, if there is one.</param>
    /// <param name="terminator">The byte that ends the text, if one does.</param>
    public abstract int Count(TValue value, int? width, char? pad, char? empty, byte? terminator);

    /// <summary>Writes the text of a checked value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="width">The size of the field when it is fixed.</param>
    /// <param name="destination">Where to write.</param>
    /// <returns>The number of bytes written.</returns>
    public abstract int Encode(TValue value, int? width, Span<byte> destination);

    /// <summary>Reads the value from its text.</summary>
    /// <param name="content">The bytes of the text.</param>
    public abstract TValue Decode(ReadOnlySpan<byte> content);

    /// <summary>Refuses text that would be read as something else, and counts its bytes.</summary>
    /// <param name="text">The text.</param>
    /// <param name="pad">The pad character when the field is fixed.</param>
    /// <param name="empty">The character of an empty field, if there is one.</param>
    /// <param name="terminator">The byte that ends the text, if one does.</param>
    protected int Check(ReadOnlySpan<char> text, char? pad, char? empty, byte? terminator)
    {
        if (!Lossy && text.Length > 0 && text[^1] == pad)
        {
            throw new ArgumentException($"\"{text}\" ends with the pad character, which a read drops.");
        }

        if (!Lossy && text.Length > 0 && text[0] == empty)
        {
            throw new ArgumentException($"\"{text}\" starts with the empty character, so it would read as no value.");
        }

        if (terminator is { } end && text.Contains((char)end))
        {
            throw new ArgumentException($"\"{text}\" contains the byte that ends it.");
        }

        return Encoding.GetByteCount(text);
    }

    /// <summary>Turns bytes back into characters in a buffer of the caller's.</summary>
    /// <param name="content">The bytes.</param>
    /// <param name="characters">The buffer.</param>
    protected ReadOnlySpan<char> Characters(ReadOnlySpan<byte> content, Span<char> characters)
        => Encoding.TryGetChars(content, characters, out int count) ? characters[..count] : throw new InvalidDataException($"A text of {content.Length} bytes is too long to be this value.");
}
