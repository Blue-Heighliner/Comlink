namespace BlueHeighliner.Comlink;

/// <summary>A text whose size is the value of an earlier field.</summary>
internal sealed class FromNode<T, TValue>(string name, BinaryProperty<T, TValue> property, SizedCodec<TValue> codec, FieldHandle size, string kind) : Node<T>(name)
{
    /// <inheritdoc />
    protected override string Kind => kind;

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        TValue field = property.Get(value);
        return codec.MeasureField(field, Length(keys));
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        int length = Length(keys);
        codec.WriteField(property.Get(value), output.Slice(position, length));
        return position + length;
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        property.Set(target, codec.ReadField(Take(input, ref position, Length(keys))));
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys) => Take(input, ref position, Length(keys));

    private int Length(Span<long> keys)
    {
        long length = keys[size.Slot];
        return length is >= 0 and <= int.MaxValue ? (int)length : throw new InvalidDataException($"{length} is not a length.");
    }
}
