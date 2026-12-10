namespace BlueHeighliner.Comlink;

/// <summary>
/// Extensions for reading fixed-layout data from a <see cref="ReadOnlySpan{T}"/> of bytes, the counterparts of <see cref="BufferWriterExtensions"/>. The span is the reading position: each call reads from the start of it and moves it past
/// what was read or skipped, as <c>BinaryReader</c> does with a stream, so the same span variable is passed on from one read to the next. Reading never allocates but for the text and numbers it returns.
/// </summary>
public static class SpanReaderExtensions
{
    extension(ref ReadOnlySpan<byte> span)
    {
        /// <summary>Takes the next <paramref name="count"/> bytes and moves the span past them.</summary>
        /// <param name="count">How many bytes to read.</param>
        /// <returns>The bytes, a slice of the span itself.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than <paramref name="count"/> bytes left.</exception>
        public ReadOnlySpan<byte> ReadBytes(int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if (span.Length < count)
            {
                throw new InvalidDataException($"{count} bytes are needed but only {span.Length} are left.");
            }

            ReadOnlySpan<byte> taken = span[..count];
            span = span[count..];
            return taken;
        }

        /// <summary>Moves the span past the next <paramref name="count"/> bytes without reading them.</summary>
        /// <param name="count">How many bytes to skip; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than <paramref name="count"/> bytes left; it is not moved.</exception>
        public void Advance(int count) => span.ReadBytes(count);

        /// <summary>Skips booleans, 1 byte each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipBool(int repeat = 1) => Skip(ref span, 1, repeat);

        /// <summary>Skips bytes, 1 byte each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipByte(int repeat = 1) => Skip(ref span, 1, repeat);

        /// <summary>Skips signed bytes, 1 byte each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipSByte(int repeat = 1) => Skip(ref span, 1, repeat);

        /// <summary>Skips 16-bit integers, 2 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipInt16(int repeat = 1) => Skip(ref span, 2, repeat);

        /// <summary>Skips unsigned 16-bit integers, 2 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipUInt16(int repeat = 1) => Skip(ref span, 2, repeat);

        /// <summary>Skips 32-bit integers, 4 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipInt32(int repeat = 1) => Skip(ref span, 4, repeat);

        /// <summary>Skips unsigned 32-bit integers, 4 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipUInt32(int repeat = 1) => Skip(ref span, 4, repeat);

        /// <summary>Skips 64-bit integers, 8 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipInt64(int repeat = 1) => Skip(ref span, 8, repeat);

        /// <summary>Skips unsigned 64-bit integers, 8 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipUInt64(int repeat = 1) => Skip(ref span, 8, repeat);

        /// <summary>Skips 128-bit integers, 16 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipInt128(int repeat = 1) => Skip(ref span, 16, repeat);

        /// <summary>Skips unsigned 128-bit integers, 16 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipUInt128(int repeat = 1) => Skip(ref span, 16, repeat);

        /// <summary>Skips half-precision numbers, 2 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipHalf(int repeat = 1) => Skip(ref span, 2, repeat);

        /// <summary>Skips single-precision numbers, 4 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipSingle(int repeat = 1) => Skip(ref span, 4, repeat);

        /// <summary>Skips double-precision numbers, 8 bytes each, without reading them.</summary>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipDouble(int repeat = 1) => Skip(ref span, 8, repeat);

        /// <summary>Skips text fields of <paramref name="length"/> bytes, without decoding or checking them.</summary>
        /// <param name="length">How many bytes each field takes, at least one.</param>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive, or <paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipText(int length, int repeat = 1)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Skip(ref span, length, repeat);
        }

        /// <summary>Skips number fields of <paramref name="length"/> bytes, without decoding or checking them.</summary>
        /// <param name="length">How many bytes each field takes, at least one.</param>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive, or <paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipNumberText(int length, int repeat = 1)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
            Skip(ref span, length, repeat);
        }

        /// <summary>Skips date fields written by <c>WriteDateText</c>, without decoding or checking them. Without a <paramref name="length"/> the format says how many bytes each takes, as for <c>ReadDateText</c>.</summary>
        /// <param name="format">The custom date and time format the dates were written with.</param>
        /// <param name="length">How many bytes each field takes, at least one, the <c>Z</c> included, or <see langword="null"/> for the length the format gives.</param>
        /// <param name="includeTimezone">Whether the text ends with <c>Z</c>; only used without a <paramref name="length"/>.</param>
        /// <param name="encoding">How the text was written, or <see langword="null"/> for UTF-8; only used without a <paramref name="length"/>.</param>
        /// <param name="repeat">How many to skip, one unless stated; zero skips nothing.</param>
        /// <exception cref="ArgumentException"><paramref name="format"/> is empty, or there is no <paramref name="length"/> and the format's text varies in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive, or <paramref name="repeat"/> is negative.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left; it is not moved.</exception>
        public void SkipDateText(string format, int? length = null, bool includeTimezone = false, Encoding? encoding = null, int repeat = 1)
        {
            ArgumentException.ThrowIfNullOrEmpty(format);
            if (length is { } stated)
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stated, nameof(length));
            }

            Skip(ref span, length ?? DateLength(format, includeTimezone, encoding ?? Encoding.UTF8), repeat);
        }

        /// <summary>Reads a field of <paramref name="length"/> bytes written by <c>WriteText</c>: the text without its trailing <paramref name="pad"/>.</summary>
        /// <param name="length">How many bytes the field takes, at least one.</param>
        /// <param name="pad">The character that fills what the text leaves of the field.</param>
        /// <param name="encoding">How the bytes become text, the one the field was written with, or <see langword="null"/> for UTF-8.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than <paramref name="length"/> bytes left.</exception>
        public string ReadText(int length, char pad = ' ', Encoding? encoding = null) => ReadField(ref span, length, pad, null, encoding) ?? string.Empty;

        /// <summary>
        /// Reads a field of <paramref name="length"/> bytes written by <c>WriteText</c> with an <paramref name="empty"/> character: the text without its trailing <paramref name="pad"/>, or <see langword="null"/> when the field begins with
        /// <paramref name="empty"/>. Text that itself begins with that character reads as empty, so pick one the text never starts with.
        /// </summary>
        /// <param name="length">How many bytes the field takes, at least one.</param>
        /// <param name="pad">The character that fills what the text leaves of the field.</param>
        /// <param name="empty">The character an empty field is filled with.</param>
        /// <param name="encoding">How the bytes become text, the one the field was written with, or <see langword="null"/> for UTF-8.</param>
        /// <returns>The text, or <see langword="null"/> for an empty field.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive, or <paramref name="empty"/> is not one byte in the encoding.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than <paramref name="length"/> bytes left.</exception>
        public string? ReadText(int length, char pad, char empty, Encoding? encoding = null) => ReadField(ref span, length, pad, empty, encoding);

        /// <summary>Reads a field of <paramref name="length"/> bytes written by <c>WriteNumberText</c>.</summary>
        /// <param name="length">How many bytes the field takes, at least one.</param>
        /// <param name="encoding">How the bytes become text, the one the field was written with, or <see langword="null"/> for UTF-8.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than <paramref name="length"/> bytes left, or the field is not a number.</exception>
        public int ReadNumberText(int length, Encoding? encoding = null) => ParseNumber(ReadField(ref span, length, ' ', null, encoding));

        /// <summary>Reads a field of <paramref name="length"/> bytes written by <c>WriteNumberText</c> with an <paramref name="empty"/> character: the number, or <see langword="null"/> for an empty field.</summary>
        /// <param name="length">How many bytes the field takes, at least one.</param>
        /// <param name="empty">The character an empty field is filled with.</param>
        /// <param name="encoding">How the bytes become text, the one the field was written with, or <see langword="null"/> for UTF-8.</param>
        /// <returns>The number, or <see langword="null"/> for an empty field.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive, or <paramref name="empty"/> is not one byte in the encoding.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than <paramref name="length"/> bytes left, or the field is not a number.</exception>
        public int? ReadNumberText(int length, char empty, Encoding? encoding = null) => ReadField(ref span, length, ' ', empty, encoding) is { } text ? ParseNumber(text) : null;

        /// <summary>
        /// Reads a date written by <c>WriteDateText</c>: the date its text parses to with <paramref name="format"/>, in UTC. With a <paramref name="length"/> the field takes that many bytes and its trailing <paramref name="pad"/> is dropped; without one,
        /// as for a date written without one, the format says how many bytes there are, which needs a format whose text is always the same length, such as <c>MMddHHmm</c> and not <c>M/d</c>. What the format leaves out, such as a year, comes from the
        /// defaults of <see cref="DateTime.ParseExact(string, string, IFormatProvider)"/>.
        /// </summary>
        /// <param name="format">The custom date and time format the date was written with, such as <c>MMddHHmm</c>.</param>
        /// <param name="length">How many bytes the field takes, at least one, the <c>Z</c> included, or <see langword="null"/> for the length the format gives.</param>
        /// <param name="pad">The character that fills what the text leaves of the field; not used without a <paramref name="length"/>.</param>
        /// <param name="includeTimezone">Whether the text ends with the <c>Z</c> that says the date is UTC.</param>
        /// <param name="encoding">How the bytes become text, the one the field was written with, or <see langword="null"/> for UTF-8.</param>
        /// <returns>The date.</returns>
        /// <exception cref="ArgumentException"><paramref name="format"/> is empty, or there is no <paramref name="length"/> and the format's text varies in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left, or the field does not fit the format, or has no <c>Z</c> when <paramref name="includeTimezone"/> says it should.</exception>
        public DateTime ReadDateText(string format, int? length = null, char pad = ' ', bool includeTimezone = false, Encoding? encoding = null)
            => ParseDate(ReadDateField(ref span, format, length, pad, null, includeTimezone, encoding) ?? string.Empty, format, includeTimezone);

        /// <summary>
        /// Reads a date written by <c>WriteDateText</c> with an <paramref name="empty"/> character: the date, or <see langword="null"/> when the field begins with <paramref name="empty"/>. An empty field is always written with a length, so leave
        /// <paramref name="length"/> out only when that length is the one the format gives.
        /// </summary>
        /// <param name="format">The custom date and time format the date was written with, such as <c>MMddHHmm</c>.</param>
        /// <param name="empty">The character an empty field is filled with.</param>
        /// <param name="length">How many bytes the field takes, at least one, the <c>Z</c> included, or <see langword="null"/> for the length the format gives.</param>
        /// <param name="pad">The character that fills what the text leaves of the field; not used without a <paramref name="length"/>.</param>
        /// <param name="includeTimezone">Whether the text ends with the <c>Z</c> that says the date is UTC.</param>
        /// <param name="encoding">How the bytes become text, the one the field was written with, or <see langword="null"/> for UTF-8.</param>
        /// <returns>The date, or <see langword="null"/> for an empty field.</returns>
        /// <exception cref="ArgumentException"><paramref name="format"/> is empty, or there is no <paramref name="length"/> and the format's text varies in length.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive, or <paramref name="empty"/> is not one byte in the encoding.</exception>
        /// <exception cref="InvalidDataException">The span has too few bytes left, or the field does not fit the format, or has no <c>Z</c> when <paramref name="includeTimezone"/> says it should.</exception>
        public DateTime? ReadDateText(string format, char empty, int? length = null, char pad = ' ', bool includeTimezone = false, Encoding? encoding = null)
            => ReadDateField(ref span, format, length, pad, empty, includeTimezone, encoding) is { } text ? ParseDate(text, format, includeTimezone) : null;

        /// <summary>Reads one byte written by <c>WriteBool</c>.</summary>
        /// <returns><see langword="true"/> for 1, <see langword="false"/> for 0.</returns>
        /// <exception cref="InvalidDataException">The span is empty, or the byte is neither 0 nor 1.</exception>
        public bool ReadBool()
        {
            byte value = span.ReadByte();
            return value is 0 or 1 ? value is 1 : throw new InvalidDataException($"{value} is not a boolean.");
        }

        /// <summary>Reads one byte.</summary>
        /// <returns>The number.</returns>
        /// <exception cref="InvalidDataException">The span is empty.</exception>
        public byte ReadByte() => ReadInteger<byte>(ref span, isUnsigned: true);

        /// <summary>Reads one byte, two's complement.</summary>
        /// <returns>The number.</returns>
        /// <exception cref="InvalidDataException">The span is empty.</exception>
        public sbyte ReadSByte() => ReadInteger<sbyte>(ref span, isUnsigned: false);

        /// <summary>Reads 2 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 2 bytes left.</exception>
        public short ReadInt16(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<short>(ref span, isUnsigned: false, endianness);

        /// <summary>Reads 2 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 2 bytes left.</exception>
        public ushort ReadUInt16(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<ushort>(ref span, isUnsigned: true, endianness);

        /// <summary>Reads 4 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 4 bytes left.</exception>
        public int ReadInt32(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<int>(ref span, isUnsigned: false, endianness);

        /// <summary>Reads 4 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 4 bytes left.</exception>
        public uint ReadUInt32(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<uint>(ref span, isUnsigned: true, endianness);

        /// <summary>Reads 8 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 8 bytes left.</exception>
        public long ReadInt64(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<long>(ref span, isUnsigned: false, endianness);

        /// <summary>Reads 8 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 8 bytes left.</exception>
        public ulong ReadUInt64(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<ulong>(ref span, isUnsigned: true, endianness);

        /// <summary>Reads 16 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 16 bytes left.</exception>
        public Int128 ReadInt128(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<Int128>(ref span, isUnsigned: false, endianness);

        /// <summary>Reads 16 bytes written in the given order as a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 16 bytes left.</exception>
        public UInt128 ReadUInt128(ByteEndianness endianness = ByteEndianness.Big) => ReadInteger<UInt128>(ref span, isUnsigned: true, endianness);

        /// <summary>Reads 2 bytes written in the given order as the IEEE 754 bits of a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 2 bytes left.</exception>
        public Half ReadHalf(ByteEndianness endianness = ByteEndianness.Big) => BitConverter.UInt16BitsToHalf(ReadInteger<ushort>(ref span, isUnsigned: true, endianness));

        /// <summary>Reads 4 bytes written in the given order as the IEEE 754 bits of a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 4 bytes left.</exception>
        public float ReadSingle(ByteEndianness endianness = ByteEndianness.Big) => BitConverter.UInt32BitsToSingle(ReadInteger<uint>(ref span, isUnsigned: true, endianness));

        /// <summary>Reads 8 bytes written in the given order as the IEEE 754 bits of a number.</summary>
        /// <param name="endianness">Which byte comes first; most significant first (big-endian, the order of network protocols) unless stated.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="endianness"/> is not a member of <see cref="ByteEndianness"/>.</exception>
        /// <exception cref="InvalidDataException">The span has fewer than 8 bytes left.</exception>
        public double ReadDouble(ByteEndianness endianness = ByteEndianness.Big) => BitConverter.UInt64BitsToDouble(ReadInteger<ulong>(ref span, isUnsigned: true, endianness));
    }

    private static void Skip(ref ReadOnlySpan<byte> span, int size, int repeat)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(repeat);
        long count = (long)size * repeat;
        if (span.Length < count)
        {
            throw new InvalidDataException($"{count} bytes are needed but only {span.Length} are left.");
        }

        span = span[(int)count..];
    }

    private static string? ReadField(ref ReadOnlySpan<byte> span, int length, char? pad, char? empty, Encoding? encoding)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        encoding ??= Encoding.UTF8;
        byte? marker = empty is { } emptyCharacter ? BufferWriterExtensions.SingleByte(emptyCharacter, encoding, nameof(empty)) : null;
        ReadOnlySpan<byte> field = span.ReadBytes(length);
        if (field[0] == marker)
        {
            return null;
        }

        string text = encoding.GetString(field);
        return pad is { } padding ? text.TrimEnd(padding) : text;
    }

    private static string? ReadDateField(ref ReadOnlySpan<byte> span, string format, int? length, char pad, char? empty, bool includeTimezone, Encoding? encoding)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        return length is { } stated
            ? ReadField(ref span, stated, pad, empty, encoding)
            : ReadField(ref span, DateLength(format, includeTimezone, encoding ?? Encoding.UTF8), null, empty, encoding);
    }

    /// <summary>How many bytes every date takes in a format whose text is always the same length.</summary>
    /// <param name="format">The date format.</param>
    /// <param name="includeTimezone">Whether a <c>Z</c> follows the date.</param>
    /// <param name="encoding">The encoding.</param>
    /// <exception cref="ArgumentException">The format's text varies in length.</exception>
    internal static int DateLength(string format, bool includeTimezone, Encoding encoding)
    {
        // The first date has the shortest form of every variable-width specifier and the second the longest, so equal lengths mean every date has that length.
        string suffix = includeTimezone ? "Z" : string.Empty;
        int shortest = encoding.GetByteCount(new DateTime(2001, 5, 1, 1, 1, 1, DateTimeKind.Utc).ToString(format, CultureInfo.InvariantCulture) + suffix);
        int longest = encoding.GetByteCount(new DateTime(1999, 12, 29, 23, 59, 59, DateTimeKind.Utc).AddTicks(TimeSpan.TicksPerSecond - 1).ToString(format, CultureInfo.InvariantCulture) + suffix);
        return shortest == longest ? shortest : throw new ArgumentException($"The text of the format {format} varies in length, so the length must be stated.", nameof(format));
    }

    private static int ParseNumber(string? text)
        => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : throw new InvalidDataException($"\"{text}\" is not a number.");

    private static DateTime ParseDate(string text, string format, bool includeTimezone)
    {
        if (includeTimezone)
        {
            text = text.EndsWith('Z') ? text[..^1] : throw new InvalidDataException($"\"{text}\" does not end with the Z of a UTC date.");
        }

        return DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime date) ? date : throw new InvalidDataException($"\"{text}\" is not a date in the format {format}.");
    }

    private static T ReadInteger<T>(ref ReadOnlySpan<byte> span, bool isUnsigned, ByteEndianness endianness = ByteEndianness.Big) where T : System.Numerics.IBinaryInteger<T>
    {
        if (endianness is not (ByteEndianness.Big or ByteEndianness.Little))
        {
            throw new ArgumentOutOfRangeException(nameof(endianness), endianness, "The byte order is not known.");
        }

        ReadOnlySpan<byte> bytes = span.ReadBytes(T.Zero.GetByteCount());
        return endianness is ByteEndianness.Big ? T.ReadBigEndian(bytes, isUnsigned) : T.ReadLittleEndian(bytes, isUnsigned);
    }
}
