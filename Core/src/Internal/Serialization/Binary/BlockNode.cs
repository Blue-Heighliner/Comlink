namespace BlueHeighliner.Comlink;

/// <summary>Neighbouring fixed parts, at offsets known when the format is compiled.</summary>
/// <typeparam name="T">The type laid out.</typeparam>
internal sealed class BlockNode<T> : Node<T>
{
    private readonly FixedNode<T>[] fields;
    private readonly int[] offsets;
    private readonly int size;
    private bool needsReading;

    /// <summary>Lays the fields out one after another.</summary>
    public BlockNode(FixedNode<T>[] fields)
        : base(fields[0].Name)
    {
        this.fields = fields;
        offsets = new int[fields.Length];
        for (int index = 0; index < fields.Length; index++)
        {
            offsets[index] = size;
            size = checked(size + fields[index].Size);
        }
    }

    /// <inheritdoc />
    public override int? FixedSize => size;

    /// <inheritdoc />
    public override bool NeedsReading => needsReading;

    /// <inheritdoc />
    protected override string Kind => "block";

    /// <inheritdoc />
    public override void Seal() => needsReading = fields.Any(field => field.NeedsReading);

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        int index = 0;
        try
        {
            for (; index < fields.Length; index++)
            {
                fields[index].MeasureField(value, keys);
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, fields[index].IsBoundary))
        {
            throw BinaryErrors.Name(exception, fields[index].Name, null);
        }

        return size;
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        Span<byte> block = output.Slice(position, size);
        for (int index = 0; index < fields.Length; index++)
        {
            fields[index].WriteField(value, block.Slice(offsets[index], fields[index].Size), keys);
        }

        return position + size;
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        if (input.Length - position < size)
        {
            Short(input.Length - position, position);
        }

        ReadOnlySpan<byte> block = input.Slice(position, size);
        int index = 0;
        try
        {
            for (; index < fields.Length; index++)
            {
                fields[index].ReadField(target, block.Slice(offsets[index], fields[index].Size), keys);
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, fields[index].IsBoundary))
        {
            throw BinaryErrors.Name(exception, fields[index].Name, position + offsets[index]);
        }

        position += size;
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        if (input.Length - position < size)
        {
            Short(input.Length - position, position);
        }

        if (needsReading)
        {
            for (int index = 0; index < fields.Length; index++)
            {
                fields[index].SkipField(input.Slice(position + offsets[index], fields[index].Size), keys);
            }
        }

        position += size;
    }

    /// <inheritdoc />
    public override void Describe(StringBuilder text, int depth, ref int? offset)
    {
        foreach (FixedNode<T> field in fields)
        {
            field.Describe(text, depth, ref offset);
        }
    }

    private void Short(int left, int position)
    {
        int index = 0;
        while (offsets[index] + fields[index].Size <= left)
        {
            index++;
        }

        throw BinaryErrors.Name(new InvalidDataException("The data ends early."), fields[index].Name, position + offsets[index]);
    }
}
