namespace BlueHeighliner.Comlink;

/// <summary>How the length of a text, or the number of items of a list, is known. A plain number is a fixed size.</summary>
public sealed class BinarySize
{
    /// <summary>Whatever is left, so it can only come last.</summary>
    public static BinarySize Rest { get; } = new(BinarySizeKind.Rest);

    /// <summary>A fixed size.</summary>
    /// <param name="length">The size, as for <see cref="Fixed"/>.</param>
    public static implicit operator BinarySize(int length) => Fixed(length);

    /// <summary>Always the same: bytes for text, items for a list.</summary>
    /// <param name="length">The size, at least one.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is not positive.</exception>
    public static BinarySize Fixed(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        return new(BinarySizeKind.Fixed) { Length = length };
    }

    /// <summary>Written in front as an unsigned integer: bytes for text, items for a list.</summary>
    /// <typeparam name="TPrefix"><see cref="byte"/>, <see cref="ushort"/> or <see cref="uint"/>.</typeparam>
    /// <param name="endianness">The byte order of the prefix, the format's unless stated.</param>
    public static BinarySize Prefixed<TPrefix>(ByteEndianness? endianness = null)
        where TPrefix : unmanaged, System.Numerics.IBinaryInteger<TPrefix>, System.Numerics.IUnsignedNumber<TPrefix>
    {
        int bytes = TPrefix.Zero.GetByteCount();
        return bytes is 1 or 2 or 4 ? new(BinarySizeKind.Prefixed) { Length = bytes, Endianness = endianness } : throw new ArgumentException("A prefix is a byte, a ushort or a uint.", nameof(TPrefix));
    }

    /// <summary>Text only: ends at a byte that follows it.</summary>
    /// <param name="terminator">The byte, below 128.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="terminator"/> is 128 or more.</exception>
    public static BinarySize Terminated(byte terminator = 0)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(terminator, (byte)0x7F);
        return new(BinarySizeKind.Terminated) { Terminator = terminator };
    }

    /// <summary>The value of an earlier integer field of the same format.</summary>
    /// <param name="field">The field.</param>
    public static BinarySize From<TValue>(IBinaryField<TValue> field)
        where TValue : System.Numerics.IBinaryInteger<TValue>
        => new(BinarySizeKind.Field) { Field = field };

    private BinarySize(BinarySizeKind kind) => Kind = kind;

    internal BinarySizeKind Kind { get; }

    internal int Length { get; private init; }

    internal ByteEndianness? Endianness { get; private init; }

    internal byte Terminator { get; private init; }

    internal object? Field { get; private init; }
}
