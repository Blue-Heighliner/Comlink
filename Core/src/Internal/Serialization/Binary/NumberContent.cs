namespace BlueHeighliner.Comlink;

/// <summary>A whole number as decimal digits, zero-filled in a fixed-size field.</summary>
internal sealed class NumberContent(Encoding encoding) : TextContent<int?>(encoding, false)
{
    private static int Capacity { get; } = 128;

    /// <inheritdoc />
    public override int Count(int? value, int? width, char? pad, char? empty, byte? terminator)
    {
        Span<char> characters = stackalloc char[Capacity];
        return Check(characters[..Format(value.GetValueOrDefault(), width, characters)], null, empty, terminator);
    }

    /// <inheritdoc />
    public override int Encode(int? value, int? width, Span<byte> destination)
    {
        Span<char> characters = stackalloc char[Capacity];
        return Encoding.GetBytes(characters[..Format(value.GetValueOrDefault(), width, characters)], destination);
    }

    /// <inheritdoc />
    public override int? Decode(ReadOnlySpan<byte> content)
    {
        Span<char> buffer = stackalloc char[Capacity];
        ReadOnlySpan<char> text = Characters(content, buffer);
        return int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) ? number : throw new InvalidDataException($"\"{text}\" is not a number.");
    }

    private int Format(int number, int? width, Span<char> characters)
    {
        Span<char> plain = stackalloc char[16];
        number.TryFormat(plain, out int length, default, CultureInfo.InvariantCulture);
        if (width is not { } size || size <= length)
        {
            plain[..length].CopyTo(characters);
            return length;
        }

        if (size > Capacity)
        {
            throw new ArgumentException($"A number field is at most {Capacity} bytes.");
        }

        int sign = number < 0 ? 1 : 0;
        characters[..size].Fill('0');
        plain[..sign].CopyTo(characters);
        plain[sign..length].CopyTo(characters[(size - length + sign)..]);
        return size;
    }
}
