namespace BlueHeighliner.Comlink;

/// <summary>A value whose layout depends on its type, behind a tag naming the type.</summary>
internal sealed class OneOfNode<T, TBase, TTag>(string name, BinaryProperty<T, TBase> property, IReadOnlyDictionary<Type, (TTag Tag, IBinaryCodec<TBase> Codec)> types, IReadOnlyDictionary<TTag, (Type Type, IBinaryCodec<TBase> Codec)> tags, ByteEndianness endianness) : Node<T>(name)
    where TBase : class
    where TTag : unmanaged, System.Numerics.IBinaryInteger<TTag>
{
    private readonly IntegerCodec<TTag> tag = new(endianness);

    /// <inheritdoc />
    public override bool IsOpenEnded => tags.Values.Any(entry => entry.Codec.IsOpenEnded);

    /// <inheritdoc />
    public override bool IsBoundary => true;

    /// <inheritdoc />
    protected override string Kind => $"one of {string.Join(", ", tags.Select(entry => $"{entry.Key}={entry.Value.Type.Name}"))}";

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        TBase field = property.Get(value) ?? throw new ArgumentException("A value is required.");
        return types.TryGetValue(field.GetType(), out (TTag Tag, IBinaryCodec<TBase> Codec) entry)
            ? tag.FixedSize.GetValueOrDefault() + entry.Codec.Measure(field)
            : throw new ArgumentException($"{field.GetType().Name} is not one of the types of the layout.");
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        TBase field = property.Get(value);
        (TTag number, IBinaryCodec<TBase> codec) = types[field.GetType()];
        position += tag.WriteMeasured(number, output[position..]);
        return position + codec.Commit(field, output[position..]);
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        ReadOnlySpan<byte> rest = input[position..];
        TBase value = Find(ref rest).Read(ref rest);
        position = input.Length - rest.Length;
        property.Set(target, value);
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        ReadOnlySpan<byte> rest = input[position..];
        Find(ref rest).Skip(ref rest);
        position = input.Length - rest.Length;
    }

    private IBinaryCodec<TBase> Find(ref ReadOnlySpan<byte> source)
    {
        TTag number = tag.Read(ref source);
        return tags.TryGetValue(number, out (Type Type, IBinaryCodec<TBase> Codec) entry) ? entry.Codec : throw new InvalidDataException($"{number} is not a known tag.");
    }
}
