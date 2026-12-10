namespace BlueHeighliner.Comlink;

/// <summary>A part that always takes the same number of bytes, so that neighbouring ones share one bounds check.</summary>
/// <typeparam name="T">The type laid out.</typeparam>
internal abstract class FixedNode<T>(string name, int size) : Node<T>(name)
{
    /// <summary>The number of bytes.</summary>
    public int Size { get; } = size;

    /// <inheritdoc />
    public override int? FixedSize => Size;

    /// <summary>Checks the value and notes its key.</summary>
    public virtual void MeasureField(T value, Span<long> keys)
    {
    }

    /// <summary>Writes every byte of the part.</summary>
    public abstract void WriteField(T value, Span<byte> field, Span<long> keys);

    /// <summary>Reads the part.</summary>
    public abstract void ReadField(T target, ReadOnlySpan<byte> field, Span<long> keys);

    /// <summary>Reads only what a later part depends on.</summary>
    public virtual void SkipField(ReadOnlySpan<byte> field, Span<long> keys)
    {
    }

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        MeasureField(value, keys);
        return Size;
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        WriteField(value, output.Slice(position, Size), keys);
        return position + Size;
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys) => ReadField(target, Take(input, ref position, Size), keys);

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys) => SkipField(Take(input, ref position, Size), keys);
}
