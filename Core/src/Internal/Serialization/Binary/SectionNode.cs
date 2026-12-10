namespace BlueHeighliner.Comlink;

/// <summary>A part preceded by its length in bytes.</summary>
internal sealed class SectionNode<T>(string name, SequenceNode<T> body, int prefix, bool bigPrefix) : Node<T>(name)
{
    /// <inheritdoc />
    public override int? FixedSize => prefix + body.FixedSize;

    /// <inheritdoc />
    public override bool NeedsReading => body.NeedsReading;

    /// <inheritdoc />
    protected override string Kind => $"section, {prefix} byte length";

    /// <inheritdoc />
    public override void Seal() => body.Seal();

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        int size = body.Measure(value, keys);
        return size <= (1L << (prefix * 8)) - 1 ? prefix + size : throw new ArgumentException($"A section of {size} bytes does not fit a length of {prefix} bytes.");
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        int end = body.Write(value, output, position + prefix, keys);
        int size = end - position - prefix;
        for (int index = 0; index < prefix; index++)
        {
            output[position + index] = (byte)(size >> (8 * (bigPrefix ? prefix - 1 - index : index)));
        }

        return end;
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        int end = End(input, ref position);
        body.Read(target, input[..end], ref position, keys);
        if (position != end)
        {
            throw new InvalidDataException($"{end - position} bytes of the section are not part of its layout.");
        }
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        int end = End(input, ref position);
        if (body.NeedsReading)
        {
            body.Skip(input[..end], ref position, keys);
        }

        position = end;
    }

    /// <inheritdoc />
    public override void Describe(StringBuilder text, int depth, ref int? offset)
    {
        int? at = offset + prefix;
        base.Describe(text, depth, ref offset);
        body.Describe(text, depth + 1, ref at);
    }

    private int End(ReadOnlySpan<byte> input, ref int position)
    {
        ReadOnlySpan<byte> bytes = Take(input, ref position, prefix);
        long size = 0;
        for (int index = 0; index < prefix; index++)
        {
            size |= (long)bytes[index] << (8 * (bigPrefix ? prefix - 1 - index : index));
        }

        return size <= input.Length - position ? position + (int)size : throw new InvalidDataException($"A section of {size} bytes is stated but only {input.Length - position} are left.");
    }
}
