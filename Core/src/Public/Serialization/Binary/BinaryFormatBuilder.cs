namespace BlueHeighliner.Comlink;

/// <summary>States the layout of a type, one field after another. Each call adds the next field.</summary>
/// <typeparam name="T">The type being laid out.</typeparam>
public interface IBinaryFormatBuilder<T>
    where T : class
{
    /// <summary>Sets the encoding and byte order of the fields stated after this call. Without it they are UTF-8 and big-endian.</summary>
    /// <param name="encoding">The encoding of text.</param>
    /// <param name="endianness">The byte order of numbers and prefixes.</param>
    void Defaults(Encoding? encoding = null, ByteEndianness? endianness = null);

    /// <summary>Says that a property is deliberately not part of the layout.</summary>
    /// <param name="property">Selects the property.</param>
    void Ignore<TValue>(Expression<Func<T, TValue>> property);

    /// <summary>One byte, 1 or 0.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    IBinaryField<bool> Bool(Expression<Func<T, bool?>> property);

    /// <summary>One unsigned byte.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    IBinaryField<byte> Byte(Expression<Func<T, byte?>> property);

    /// <summary>One signed byte.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    IBinaryField<sbyte> SByte(Expression<Func<T, sbyte?>> property);

    /// <summary>A 16-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<short> Int16(Expression<Func<T, short?>> property, ByteEndianness? endianness = null);

    /// <summary>An unsigned 16-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<ushort> UInt16(Expression<Func<T, ushort?>> property, ByteEndianness? endianness = null);

    /// <summary>A 32-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<int> Int32(Expression<Func<T, int?>> property, ByteEndianness? endianness = null);

    /// <summary>An unsigned 32-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<uint> UInt32(Expression<Func<T, uint?>> property, ByteEndianness? endianness = null);

    /// <summary>A 64-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<long> Int64(Expression<Func<T, long?>> property, ByteEndianness? endianness = null);

    /// <summary>An unsigned 64-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<ulong> UInt64(Expression<Func<T, ulong?>> property, ByteEndianness? endianness = null);

    /// <summary>A 128-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<Int128> Int128(Expression<Func<T, Int128?>> property, ByteEndianness? endianness = null);

    /// <summary>An unsigned 128-bit integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<UInt128> UInt128(Expression<Func<T, UInt128?>> property, ByteEndianness? endianness = null);

    /// <summary>A half-precision number.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<Half> Half(Expression<Func<T, Half?>> property, ByteEndianness? endianness = null);

    /// <summary>A single-precision number.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<float> Single(Expression<Func<T, float?>> property, ByteEndianness? endianness = null);

    /// <summary>A double-precision number.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<double> Double(Expression<Func<T, double?>> property, ByteEndianness? endianness = null);

    /// <summary>An enum member, as its underlying integer.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    IBinaryField<TEnum> Enum<TEnum>(Expression<Func<T, TEnum?>> property, ByteEndianness? endianness = null)
        where TEnum : struct, Enum;

    /// <summary>Text. A write is refused when the text would not read back as it is: too long, ending in the pad, starting with the empty character, containing the terminator or not representable in the encoding.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="length">How the length is known.</param>
    /// <param name="pad">What fills the end of a fixed-size field.</param>
    /// <param name="empty">What fills a fixed-size field when there is no value, or <see langword="null"/> when there always is one.</param>
    /// <param name="encoding">How text becomes bytes, the format's unless stated.</param>
    /// <param name="lossy">Whether a value that will not read back as it is may be written.</param>
    void Text(Expression<Func<T, string?>> property, BinarySize length, char pad = ' ', char? empty = null, Encoding? encoding = null, bool lossy = false);

    /// <summary>A whole number as decimal digit text, zero-filled in a fixed-size field.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="length">How the length is known.</param>
    /// <param name="empty">What fills a fixed-size field when there is no value, or <see langword="null"/> when there always is one.</param>
    /// <param name="encoding">How text becomes bytes, the format's unless stated.</param>
    IBinaryField<int> NumberText(Expression<Func<T, int?>> property, BinarySize length, char? empty = null, Encoding? encoding = null);

    /// <summary>A UTC date as formatted text. A write is refused when the date would not read back as it is, such as when the format drops part of it.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="format">The custom date and time format.</param>
    /// <param name="length">How the length is known, or <see langword="null"/> for the one a fixed-width format gives.</param>
    /// <param name="pad">What fills the end of a fixed-size field.</param>
    /// <param name="empty">What fills a fixed-size field when there is no value, or <see langword="null"/> when there always is one.</param>
    /// <param name="includeTimezone">Whether a <c>Z</c> follows the date.</param>
    /// <param name="encoding">How text becomes bytes, the format's unless stated.</param>
    /// <param name="lossy">Whether a value that will not read back as it is may be written.</param>
    void DateText(Expression<Func<T, DateTime?>> property, string format, BinarySize? length = null, char pad = ' ', char? empty = null, bool includeTimezone = false, Encoding? encoding = null, bool lossy = false);

    /// <summary>A UTC date as a count of units since an epoch.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="epoch">The UTC date counted from.</param>
    /// <param name="unit">What one count is, a second unless stated.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    /// <param name="lossy">Whether a value that will not read back as it is may be written.</param>
    void Timestamp<TStorage>(Expression<Func<T, DateTime?>> property, DateTime epoch, TimeSpan? unit = null, ByteEndianness? endianness = null, bool lossy = false)
        where TStorage : unmanaged, System.Numerics.IBinaryInteger<TStorage>;

    /// <summary>Bytes that are always the same: written as given and checked on read.</summary>
    /// <param name="bytes">The bytes.</param>
    void Constant(params ReadOnlySpan<byte> bytes);

    /// <summary>Bytes with no meaning: written as zero and passed over on read.</summary>
    /// <param name="count">How many bytes.</param>
    void Reserved(int count);

    /// <summary>A group of bytes divided into bit fields, which together must fill it exactly.</summary>
    /// <param name="bytes">The size of the group.</param>
    /// <param name="endianness"><see cref="BitEndianness.Big"/> fills from the most significant bit of the first byte, <see cref="BitEndianness.Little"/> from the least; it is also the byte order of a field that spans bytes.</param>
    /// <param name="define">States the bit fields in order.</param>
    void Bits(int bytes, BitEndianness endianness, Action<IBinaryBitsBuilder<T>> define);

    /// <summary>A value laid out by a codec, such as the format of a nested type.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="codec">The layout of the value.</param>
    void Value<TValue>(Expression<Func<T, TValue?>> property, IBinaryCodec<TValue> codec);

    /// <summary>A list. The property is a list or an array.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="count">How the number of items is known.</param>
    /// <param name="item">The layout of each item.</param>
    void List<TItem>(Expression<Func<T, IReadOnlyList<TItem>?>> property, BinarySize count, IBinaryCodec<TItem> item);

    /// <summary>Lays out one of several parts, chosen by the value of an earlier field.</summary>
    /// <param name="field">The field that chooses.</param>
    /// <param name="cases">States the parts.</param>
    void Switch<TKey>(IBinaryField<TKey> field, Action<IBinarySwitchBuilder<T, TKey>> cases);

    /// <summary>A part that is only there when a condition on an earlier field holds.</summary>
    /// <param name="field">The field the condition is about.</param>
    /// <param name="condition">Whether the part is there.</param>
    /// <param name="define">States the part.</param>
    void When<TKey>(IBinaryField<TKey> field, Func<TKey, bool> condition, Action<IBinaryFormatBuilder<T>> define);

    /// <summary>A part that is only there when an earlier boolean field is set.</summary>
    /// <param name="field">The field.</param>
    /// <param name="define">States the part.</param>
    void When(IBinaryField<bool> field, Action<IBinaryFormatBuilder<T>> define);

    /// <summary>A value whose layout depends on its type: a tag naming the type, then the value.</summary>
    /// <param name="property">Selects the property, such as <c>x => x.Id</c>. Its type is the field's, or the nullable form of it inside a condition.</param>
    /// <param name="cases">States the types.</param>
    void OneOf<TBase, TTag>(Expression<Func<T, TBase?>> property, Action<IBinaryOneOfBuilder<TBase, TTag>> cases)
        where TBase : class
        where TTag : unmanaged, System.Numerics.IBinaryInteger<TTag>;

    /// <summary>A checksum of every byte of the format before it, computed on write and verified on read.</summary>
    /// <param name="compute">Computes the checksum.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    void Checksum<TValue>(BinaryChecksum<TValue> compute, ByteEndianness? endianness = null)
        where TValue : unmanaged, System.Numerics.IBinaryInteger<TValue>;

    /// <summary>A part preceded by its length in bytes, computed on write and verified on read, so a reader can pass over it.</summary>
    /// <param name="define">States the part.</param>
    /// <param name="endianness">The byte order, the format's unless stated.</param>
    void Section<TPrefix>(Action<IBinaryFormatBuilder<T>> define, ByteEndianness? endianness = null)
        where TPrefix : unmanaged, System.Numerics.IBinaryInteger<TPrefix>, System.Numerics.IUnsignedNumber<TPrefix>;
}
