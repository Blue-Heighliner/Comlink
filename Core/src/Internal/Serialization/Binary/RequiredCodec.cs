namespace BlueHeighliner.Comlink;

/// <summary>A codec of a value that is always there, over one that also allows none.</summary>
/// <typeparam name="TValue">The type of the value.</typeparam>
/// <typeparam name="TWire">The type of the codec underneath.</typeparam>
internal sealed class RequiredCodec<TValue, TWire>(SizedCodec<TWire> codec, Func<TValue, TWire> wrap, Func<TWire, TValue> unwrap) : IMeasuredCodec<TValue>
{
    /// <inheritdoc />
    public int? FixedSize => codec.FixedSize;

    /// <inheritdoc />
    public bool IsOpenEnded => codec.IsOpenEnded;

    /// <inheritdoc />
    public int Measure(TValue value) => codec.Measure(wrap(value));

    /// <inheritdoc />
    public int Write(TValue value, Span<byte> destination) => codec.Write(wrap(value), destination);

    /// <inheritdoc />
    public int WriteMeasured(TValue value, Span<byte> destination) => codec.WriteMeasured(wrap(value), destination);

    /// <inheritdoc />
    public TValue Read(ref ReadOnlySpan<byte> source) => unwrap(codec.Read(ref source));

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source) => codec.Skip(ref source);
}
