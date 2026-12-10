namespace BlueHeighliner.Comlink;

/// <summary>The codec of one of the types a value can be, taking it as the declared type.</summary>
/// <typeparam name="TBase">The declared type.</typeparam>
/// <typeparam name="TDerived">The type of the codec.</typeparam>
internal sealed class DerivedCodec<TBase, TDerived>(IBinaryCodec<TDerived> codec) : IMeasuredCodec<TBase>
    where TDerived : TBase
{
    /// <inheritdoc />
    public int? FixedSize => codec.FixedSize;

    /// <inheritdoc />
    public bool IsOpenEnded => codec.IsOpenEnded;

    /// <inheritdoc />
    public int Measure(TBase value) => codec.Measure((TDerived)value!);

    /// <inheritdoc />
    public int Write(TBase value, Span<byte> destination) => codec.Write((TDerived)value!, destination);

    /// <inheritdoc />
    public int WriteMeasured(TBase value, Span<byte> destination) => codec.Commit((TDerived)value!, destination);

    /// <inheritdoc />
    public TBase Read(ref ReadOnlySpan<byte> source) => codec.Read(ref source);

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source) => codec.Skip(ref source);
}
