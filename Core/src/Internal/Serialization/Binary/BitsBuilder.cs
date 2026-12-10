namespace BlueHeighliner.Comlink;

/// <summary>Collects the bit fields of a group.</summary>
internal sealed class BitsBuilder<T>(FormatBuilder<T> format) : IBinaryBitsBuilder<T>
    where T : class
{
    private static void Require(int bits, int available)
    {
        if (bits < 1 || bits > Math.Min(64, available))
        {
            throw new InvalidOperationException($"A bit field of this type takes 1 to {Math.Min(64, available)} bits, not {bits}.");
        }
    }

    /// <summary>The fields so far, reserved bits left out.</summary>
    public List<BitField<T>> Fields { get; } = [];

    /// <summary>How many bits are stated so far.</summary>
    public int Width { get; private set; }

    /// <inheritdoc />
    public IBinaryField<bool> Flag(Expression<Func<T, bool>> property) => Add(property, 1, value => value ? 1UL : 0UL, bits => bits is 1);

    /// <inheritdoc />
    public IBinaryField<TValue> UInt<TValue>(Expression<Func<T, TValue>> property, int bits)
        where TValue : struct, System.Numerics.IBinaryInteger<TValue>
    {
        bool signed = TValue.IsNegative(unchecked(TValue.Zero - TValue.One));
        Require(bits, (TValue.Zero.GetByteCount() * 8) - (signed ? 1 : 0));
        ulong mask = ulong.MaxValue >> (64 - bits);
        return Add(
            property,
            bits,
            value => !TValue.IsNegative(value) && System.UInt128.CreateChecked(value) <= mask ? ulong.CreateChecked(value) : throw new ArgumentException($"{value} does not fit {bits} unsigned bits."),
            TValue.CreateChecked);
    }

    /// <inheritdoc />
    public IBinaryField<TValue> Int<TValue>(Expression<Func<T, TValue>> property, int bits)
        where TValue : struct, System.Numerics.IBinaryInteger<TValue>
    {
        if (!TValue.IsNegative(unchecked(TValue.Zero - TValue.One)))
        {
            throw new InvalidOperationException($"A signed bit field needs a signed type, not {typeof(TValue).Name}.");
        }

        Require(bits, TValue.Zero.GetByteCount() * 8);
        ulong mask = ulong.MaxValue >> (64 - bits);
        long highest = (long)(mask >> 1);
        long lowest = -highest - 1;
        int shift = 64 - bits;
        return Add(
            property,
            bits,
            value => System.Int128.CreateChecked(value) is System.Int128 number && number >= lowest && number <= highest
                ? unchecked((ulong)(long)number) & mask
                : throw new ArgumentException($"{value} does not fit {bits} signed bits."),
            raw => TValue.CreateChecked(unchecked((long)(raw << shift)) >> shift));
    }

    /// <inheritdoc />
    public IBinaryField<TEnum> Enum<TEnum>(Expression<Func<T, TEnum>> property, int bits)
        where TEnum : struct, Enum
    {
        Require(bits, Unsafe.SizeOf<TEnum>() * 8);
        ulong mask = ulong.MaxValue >> (64 - bits);
        Func<TEnum, long> toKey = Keys.To<TEnum>()!;
        Func<long, TEnum> fromKey = Keys.From<TEnum>();
        return Add(
            property,
            bits,
            value => unchecked((ulong)toKey(value)) is ulong raw && raw <= mask ? raw : throw new ArgumentException($"{value} does not fit {bits} bits."),
            raw => fromKey(unchecked((long)raw)));
    }

    /// <inheritdoc />
    public void Reserved(int bits)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bits);
        Width = checked(Width + bits);
    }

    private IBinaryField<TValue> Add<TValue>(Expression<Func<T, TValue>> property, int bits, Func<TValue, ulong> encode, Func<ulong, TValue> decode)
    {
        (string name, BinaryProperty<T, TValue> mapped, FieldHandle<TValue> handle) = format.MapBits(property);
        Fields.Add(new BitField<T, TValue> { Name = name, Offset = Width, Width = bits, Property = mapped, Handle = handle, Encode = encode, Decode = decode });
        Width = checked(Width + bits);
        return handle;
    }
}
