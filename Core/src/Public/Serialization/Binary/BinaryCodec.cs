namespace BlueHeighliner.Comlink;

/// <summary>
/// Writes, reads and skips one value. Formats and the codecs of <see cref="BinaryCodec"/> are codecs, and a host can implement its own for a layout the builder cannot state, to use as a field or list item of a format.
/// </summary>
/// <typeparam name="TValue">The type of the value.</typeparam>
public interface IBinaryCodec<TValue>
{
    /// <summary>How many bytes every value takes, or <see langword="null"/> when it depends on the value.</summary>
    int? FixedSize { get; }

    /// <summary>Whether a read takes everything that is left, so that nothing can follow it.</summary>
    bool IsOpenEnded => false;

    /// <summary>Checks that the value can be written and says how many bytes it takes.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The number of bytes <see cref="Write"/> writes.</returns>
    /// <exception cref="ArgumentException">The value cannot be written so that it reads back the same.</exception>
    int Measure(TValue value);

    /// <summary>Writes the value to the start of <paramref name="destination"/>, every byte of it included.</summary>
    /// <param name="value">The value.</param>
    /// <param name="destination">Where to write, at least as long as <see cref="Measure"/> says.</param>
    /// <returns>The number of bytes written, the number <see cref="Measure"/> says.</returns>
    int Write(TValue value, Span<byte> destination);

    /// <summary>Reads a value from the start of <paramref name="source"/> and moves it past the value.</summary>
    /// <param name="source">The data.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">The data ends early or is not a value.</exception>
    TValue Read(ref ReadOnlySpan<byte> source);

    /// <summary>Moves <paramref name="source"/> past one value without reading it.</summary>
    /// <param name="source">The data.</param>
    /// <exception cref="InvalidDataException">The data ends early.</exception>
    void Skip(ref ReadOnlySpan<byte> source);
}

/// <summary>The codecs of single values, mainly for the items of a list.</summary>
public static class BinaryCodec
{
    /// <summary>One byte, 1 or 0.</summary>
    public static IBinaryCodec<bool> Bool() => new BoolCodec();

    /// <summary>One unsigned byte.</summary>
    public static IBinaryCodec<byte> Byte() => new IntegerCodec<byte>(ByteEndianness.Big);

    /// <summary>One signed byte.</summary>
    public static IBinaryCodec<sbyte> SByte() => new IntegerCodec<sbyte>(ByteEndianness.Big);

    /// <summary>A 16-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<short> Int16(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<short>(endianness);

    /// <summary>An unsigned 16-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<ushort> UInt16(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<ushort>(endianness);

    /// <summary>A 32-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<int> Int32(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<int>(endianness);

    /// <summary>An unsigned 32-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<uint> UInt32(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<uint>(endianness);

    /// <summary>A 64-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<long> Int64(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<long>(endianness);

    /// <summary>An unsigned 64-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<ulong> UInt64(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<ulong>(endianness);

    /// <summary>A 128-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<Int128> Int128(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<Int128>(endianness);

    /// <summary>An unsigned 128-bit integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<UInt128> UInt128(ByteEndianness endianness = ByteEndianness.Big) => new IntegerCodec<UInt128>(endianness);

    /// <summary>A half-precision number.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<Half> Half(ByteEndianness endianness = ByteEndianness.Big) => new HalfCodec(endianness);

    /// <summary>A single-precision number.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<float> Single(ByteEndianness endianness = ByteEndianness.Big) => new SingleCodec(endianness);

    /// <summary>A double-precision number.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<double> Double(ByteEndianness endianness = ByteEndianness.Big) => new DoubleCodec(endianness);

    /// <summary>An enum member, as its underlying integer.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<TEnum> Enum<TEnum>(ByteEndianness endianness = ByteEndianness.Big)
        where TEnum : struct, Enum
        => EnumCodecs.Create<TEnum>(endianness);

    /// <summary>Text laid out as <paramref name="length"/> says.</summary>
    /// <param name="length">The size of each text; not <see cref="BinarySize.From{TValue}"/>.</param>
    /// <param name="pad">What fills the end of a fixed-size field.</param>
    /// <param name="encoding">How text becomes bytes, UTF-8 unless stated.</param>
    /// <param name="lossy">Whether text that will not read back as it is may be written.</param>
    public static IBinaryCodec<string> Text(BinarySize length, char pad = ' ', Encoding? encoding = null, bool lossy = false)
        => new RequiredCodec<string, string?>(SizedCodecs.Text(Alone(length), pad, null, encoding ?? Encoding.UTF8, ByteEndianness.Big, lossy), value => value, value => value ?? string.Empty);

    /// <summary>A whole number as decimal digit text, zero-filled when <paramref name="length"/> is fixed.</summary>
    /// <param name="length">The size of each number; not <see cref="BinarySize.From{TValue}"/>.</param>
    /// <param name="encoding">How text becomes bytes, UTF-8 unless stated.</param>
    public static IBinaryCodec<int> NumberText(BinarySize length, Encoding? encoding = null)
        => new RequiredCodec<int, int?>(SizedCodecs.Number(Alone(length), null, encoding ?? Encoding.UTF8, ByteEndianness.Big), value => value, value => value.GetValueOrDefault());

    /// <summary>A UTC date as formatted text.</summary>
    /// <param name="format">The custom date and time format.</param>
    /// <param name="length">The size of each date, or <see langword="null"/> for the one the format gives; not <see cref="BinarySize.From{TValue}"/>.</param>
    /// <param name="pad">What fills the end of a fixed-size field.</param>
    /// <param name="includeTimezone">Whether a <c>Z</c> follows the date.</param>
    /// <param name="encoding">How text becomes bytes, UTF-8 unless stated.</param>
    /// <param name="lossy">Whether a date that will not read back as it is may be written.</param>
    public static IBinaryCodec<DateTime> DateText(string format, BinarySize? length = null, char pad = ' ', bool includeTimezone = false, Encoding? encoding = null, bool lossy = false)
        => new RequiredCodec<DateTime, DateTime?>(SizedCodecs.Date(format, length is null ? null : Alone(length), pad, null, includeTimezone, encoding ?? Encoding.UTF8, ByteEndianness.Big, lossy), value => value, value => value.GetValueOrDefault());

    /// <summary>A UTC date as a count of units since an epoch.</summary>
    /// <typeparam name="TStorage">The integer written.</typeparam>
    /// <param name="epoch">The UTC date counted from.</param>
    /// <param name="unit">What one count is, a second unless stated.</param>
    /// <param name="endianness">The byte order.</param>
    /// <param name="lossy">Whether a date between two counts may be written, rounded down.</param>
    public static IBinaryCodec<DateTime> Timestamp<TStorage>(DateTime epoch, TimeSpan? unit = null, ByteEndianness endianness = ByteEndianness.Big, bool lossy = false)
        where TStorage : unmanaged, System.Numerics.IBinaryInteger<TStorage>
        => new TimestampCodec<TStorage>(epoch, unit, endianness, lossy);

    private static BinarySize Alone(BinarySize length)
        => length.Kind is BinarySizeKind.Field ? throw new ArgumentException("A codec on its own has no earlier field to take its length from.", nameof(length)) : length;
}
