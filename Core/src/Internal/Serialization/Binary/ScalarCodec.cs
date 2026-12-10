namespace BlueHeighliner.Comlink;

/// <summary>A codec of a value that always takes the same number of bytes and cannot fail to be written.</summary>
/// <typeparam name="TValue">The type of the value.</typeparam>
internal abstract class ScalarCodec<TValue>(int size) : IMeasuredCodec<TValue>, IInfallibleCodec
{
    /// <inheritdoc />
    public int? FixedSize => size;

    /// <inheritdoc />
    public int Measure(TValue value) => size;

    /// <inheritdoc />
    public int Write(TValue value, Span<byte> destination) => WriteMeasured(value, destination);

    /// <inheritdoc />
    public int WriteMeasured(TValue value, Span<byte> destination)
    {
        Encode(value, destination[..size]);
        return size;
    }

    /// <inheritdoc />
    public TValue Read(ref ReadOnlySpan<byte> source) => Decode(source.ReadBytes(size));

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source) => source.Advance(size);

    /// <summary>Writes the value into exactly its bytes.</summary>
    /// <param name="value">The value.</param>
    /// <param name="field">The bytes.</param>
    public abstract void Encode(TValue value, Span<byte> field);

    /// <summary>Reads the value from exactly its bytes.</summary>
    /// <param name="field">The bytes.</param>
    public abstract TValue Decode(ReadOnlySpan<byte> field);
}
