namespace BlueHeighliner.Comlink;

/// <summary>An enum member as its underlying integer.</summary>
/// <typeparam name="TEnum">The enum.</typeparam>
/// <typeparam name="TStorage">Its underlying type.</typeparam>
internal sealed class EnumCodec<TEnum, TStorage>(ByteEndianness endianness) : IMeasuredCodec<TEnum>, IInfallibleCodec
    where TEnum : struct, Enum
    where TStorage : unmanaged, System.Numerics.IBinaryInteger<TStorage>
{
    private readonly IntegerCodec<TStorage> storage = new(endianness);

    /// <inheritdoc />
    public int? FixedSize => storage.FixedSize;

    /// <inheritdoc />
    public int Measure(TEnum value) => storage.FixedSize.GetValueOrDefault();

    /// <inheritdoc />
    public int Write(TEnum value, Span<byte> destination) => WriteMeasured(value, destination);

    /// <inheritdoc />
    public int WriteMeasured(TEnum value, Span<byte> destination) => storage.WriteMeasured(Unsafe.BitCast<TEnum, TStorage>(value), destination);

    /// <inheritdoc />
    public TEnum Read(ref ReadOnlySpan<byte> source) => Unsafe.BitCast<TStorage, TEnum>(storage.Read(ref source));

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source) => storage.Skip(ref source);
}
