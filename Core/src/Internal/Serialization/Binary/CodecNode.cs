namespace BlueHeighliner.Comlink;

/// <summary>A property laid out by a codec whose size depends on the value.</summary>
internal sealed class CodecNode<T, TValue>(string name, BinaryProperty<T, TValue> property, IBinaryCodec<TValue> codec, FieldHandle<TValue>? handle, bool boundary, string kind) : Node<T>(name)
{
    /// <inheritdoc />
    public override bool IsOpenEnded => codec.IsOpenEnded;

    /// <inheritdoc />
    public override bool NeedsReading => handle is { Slot: >= 0 };

    /// <inheritdoc />
    public override bool IsBoundary => boundary;

    /// <inheritdoc />
    protected override string Kind => kind;

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        TValue field = property.Get(value) ?? throw new ArgumentException("A value is required.");
        int size = codec.Measure(field);
        handle?.Keep(field, keys);
        return size;
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys) => position + codec.Commit(property.Get(value), output[position..]);

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        ReadOnlySpan<byte> rest = input[position..];
        TValue value = codec.Read(ref rest);
        position = input.Length - rest.Length;
        property.Set(target, value);
        handle?.Keep(value, keys);
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        ReadOnlySpan<byte> rest = input[position..];
        if (NeedsReading)
        {
            handle!.Keep(codec.Read(ref rest), keys);
        }
        else
        {
            codec.Skip(ref rest);
        }

        position = input.Length - rest.Length;
    }
}
