namespace BlueHeighliner.Comlink;

/// <summary>A text in the room a <see cref="BinarySize"/> says it has.</summary>
/// <typeparam name="TValue">The type of the value, whose default is no value.</typeparam>
internal sealed class SizedCodec<TValue> : IMeasuredCodec<TValue>
{
    private static TValue Required(TValue value) => value ?? throw new ArgumentException("A value is required.");

    private readonly TextContent<TValue> content;
    private readonly BinarySizeKind kind;
    private readonly int length;
    private readonly bool bigPrefix;
    private readonly byte terminator;
    private readonly char? pad;
    private readonly char? empty;
    private readonly byte? padByte;
    private readonly byte? emptyByte;

    /// <summary>Creates the codec.</summary>
    /// <param name="content">The text.</param>
    /// <param name="size">How the length is known.</param>
    /// <param name="pad">What fills the end of a fixed-size field, or <see langword="null"/> when the text fills it itself.</param>
    /// <param name="empty">What fills a fixed-size field with no value.</param>
    /// <param name="endianness">The byte order of a prefix the size does not state one for.</param>
    public SizedCodec(TextContent<TValue> content, BinarySize size, char? pad, char? empty, ByteEndianness endianness)
    {
        this.content = content;
        kind = size.Kind;
        length = size.Length;
        bigPrefix = (size.Endianness ?? endianness) is ByteEndianness.Big;
        terminator = size.Terminator;
        bool field = kind is BinarySizeKind.Fixed or BinarySizeKind.Field;
        if (empty is { } emptyCharacter)
        {
            if (!field)
            {
                throw new ArgumentException("An empty character needs a field of a fixed size.");
            }

            if (empty == pad)
            {
                throw new ArgumentException("The empty character must differ from the pad character.");
            }

            this.empty = empty;
            emptyByte = BufferWriterExtensions.SingleByte(emptyCharacter, content.Encoding, nameof(empty));
        }

        if (field && pad is { } padCharacter)
        {
            this.pad = pad;
            padByte = BufferWriterExtensions.SingleByte(padCharacter, content.Encoding, nameof(pad));
        }
        if (kind is BinarySizeKind.Terminated && content.Encoding.GetByteCount("0") != 1)
        {
            throw new ArgumentException("A terminated text needs an encoding of one byte for each ASCII character.");
        }
    }

    /// <inheritdoc />
    public int? FixedSize => kind is BinarySizeKind.Fixed ? length : null;

    /// <inheritdoc />
    public bool IsOpenEnded => kind is BinarySizeKind.Rest;

    /// <summary>Whether the field can have no value.</summary>
    public bool AcceptsNone => emptyByte is not null;

    /// <inheritdoc />
    public int Measure(TValue value)
    {
        if (kind is BinarySizeKind.Fixed)
        {
            return MeasureField(value, length);
        }

        int count = content.Count(Required(value), null, null, null, kind is BinarySizeKind.Terminated ? terminator : null);
        switch (kind)
        {
            case BinarySizeKind.Prefixed:
                return count <= (1L << (length * 8)) - 1 ? length + count : throw new ArgumentException($"A text of {count} bytes does not fit a prefix of {length} bytes.");
            case BinarySizeKind.Terminated:
                return count + 1;
            default:
                return count;
        }
    }

    /// <summary>Checks a value for a field of a given size.</summary>
    /// <param name="value">The value.</param>
    /// <param name="size">The size.</param>
    /// <returns>The size.</returns>
    public int MeasureField(TValue value, int size)
    {
        if (value is null)
        {
            if (!AcceptsNone || size is 0)
            {
                Required(value);
            }

            return size;
        }

        int count = content.Count(value, size, pad, empty, null);
        return count <= size ? size : throw new ArgumentException($"The text takes {count} bytes, more than the field of {size}.");
    }

    /// <inheritdoc />
    public int Write(TValue value, Span<byte> destination)
    {
        Measure(value);
        return WriteMeasured(value, destination);
    }

    /// <inheritdoc />
    public int WriteMeasured(TValue value, Span<byte> destination)
    {
        switch (kind)
        {
            case BinarySizeKind.Fixed:
                WriteField(value, destination[..length]);
                return length;
            case BinarySizeKind.Prefixed:
                int count = content.Encode(value, null, destination[length..]);
                for (int index = 0; index < length; index++)
                {
                    destination[index] = (byte)(count >> (8 * (bigPrefix ? length - 1 - index : index)));
                }

                return length + count;
            case BinarySizeKind.Terminated:
                int written = content.Encode(value, null, destination);
                destination[written] = terminator;
                return written + 1;
            default:
                return content.Encode(value, null, destination);
        }
    }

    /// <summary>Writes a measured value into a field of exactly its size.</summary>
    /// <param name="value">The value.</param>
    /// <param name="field">The field.</param>
    public void WriteField(TValue value, Span<byte> field)
    {
        if (value is null)
        {
            field.Fill(emptyByte.GetValueOrDefault());
            return;
        }

        int count = content.Encode(value, field.Length, field);
        field[count..].Fill(padByte.GetValueOrDefault());
    }

    /// <inheritdoc />
    public TValue Read(ref ReadOnlySpan<byte> source)
    {
        switch (kind)
        {
            case BinarySizeKind.Fixed:
                return ReadField(source.ReadBytes(length));
            case BinarySizeKind.Prefixed:
                return Decode(source.ReadBytes(ReadPrefix(ref source)));
            case BinarySizeKind.Terminated:
                int end = FindEnd(source);
                TValue value = Decode(source[..end]);
                source = source[(end + 1)..];
                return value;
            default:
                TValue rest = Decode(source);
                source = [];
                return rest;
        }
    }

    /// <summary>Reads the value from a field of exactly its size.</summary>
    /// <param name="field">The field.</param>
    public TValue ReadField(ReadOnlySpan<byte> field)
    {
        if (field.Length > 0 && field[0] == emptyByte)
        {
            return default!;
        }

        return Decode(padByte is { } padding ? field.TrimEnd(padding) : field);
    }

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source)
    {
        switch (kind)
        {
            case BinarySizeKind.Fixed:
                source.Advance(length);
                break;
            case BinarySizeKind.Prefixed:
                source.Advance(ReadPrefix(ref source));
                break;
            case BinarySizeKind.Terminated:
                source = source[(FindEnd(source) + 1)..];
                break;
            default:
                source = [];
                break;
        }
    }

    private TValue Decode(ReadOnlySpan<byte> bytes)
    {
        try
        {
            return content.Decode(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("The text is not valid in its encoding.", exception);
        }
    }

    private int FindEnd(ReadOnlySpan<byte> source)
    {
        int end = source.IndexOf(terminator);
        return end >= 0 ? end : throw new InvalidDataException("The text has no end.");
    }

    private int ReadPrefix(ref ReadOnlySpan<byte> source)
    {
        ReadOnlySpan<byte> prefix = source.ReadBytes(length);
        long count = 0;
        for (int index = 0; index < length; index++)
        {
            count |= (long)prefix[index] << (8 * (bigPrefix ? length - 1 - index : index));
        }

        return count <= source.Length ? (int)count : throw new InvalidDataException($"A text of {count} bytes is stated but only {source.Length} are left.");
    }
}
