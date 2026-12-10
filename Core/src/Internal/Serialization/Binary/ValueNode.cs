namespace BlueHeighliner.Comlink;

/// <summary>A property laid out by a codec of a fixed size.</summary>
internal sealed class ValueNode<T, TValue>(string name, BinaryProperty<T, TValue> property, IBinaryCodec<TValue> codec, FieldHandle<TValue>? handle, bool acceptsNone, bool boundary, string kind)
    : FixedNode<T>(name, codec.FixedSize.GetValueOrDefault())
{
    private readonly ScalarCodec<TValue>? scalar = codec as ScalarCodec<TValue>;
    private bool checks = true;

    /// <inheritdoc />
    public override bool NeedsReading => handle is { Slot: >= 0 };

    /// <inheritdoc />
    public override bool IsBoundary => boundary;

    /// <inheritdoc />
    protected override string Kind => kind;

    /// <inheritdoc />
    public override void Seal() => checks = codec is not IInfallibleCodec || property.CanRefuse || NeedsReading;

    /// <inheritdoc />
    public override void MeasureField(T value, Span<long> keys)
    {
        if (!checks)
        {
            return;
        }

        TValue field = property.Get(value);
        if (field is null && !acceptsNone)
        {
            throw new ArgumentException("A value is required.");
        }

        if (codec.Measure(field) != Size)
        {
            throw new InvalidOperationException($"The codec of {Name} did not measure its fixed size.");
        }

        handle?.Keep(field, keys);
    }

    /// <inheritdoc />
    public override void WriteField(T value, Span<byte> field, Span<long> keys)
    {
        // A scalar is given exactly its bytes, so it can be encoded straight into them.
        if (scalar is not null)
        {
            scalar.Encode(property.Get(value), field);
            return;
        }

        codec.Commit(property.Get(value), field);
    }

    /// <inheritdoc />
    public override void ReadField(T target, ReadOnlySpan<byte> field, Span<long> keys)
    {
        TValue value = scalar is not null ? scalar.Decode(field) : codec.Read(ref field);
        property.Set(target, value);
        handle?.Keep(value, keys);
    }

    /// <inheritdoc />
    public override void SkipField(ReadOnlySpan<byte> field, Span<long> keys)
    {
        if (NeedsReading)
        {
            handle!.Keep(codec.Read(ref field), keys);
        }
    }
}
