namespace BlueHeighliner.Comlink;

/// <summary>The parts of a format, or of a part of one, in order.</summary>
/// <typeparam name="T">The type laid out.</typeparam>
internal sealed class SequenceNode<T>(string name, List<Node<T>> parts) : Node<T>(name)
{
    private Node<T>[] nodes = [];
    private int? fixedSize;
    private bool openEnded;
    private bool needsReading;

    /// <inheritdoc />
    public override int? FixedSize => fixedSize;

    /// <inheritdoc />
    public override bool IsOpenEnded => openEnded;

    /// <inheritdoc />
    public override bool NeedsReading => needsReading;

    /// <inheritdoc />
    protected override string Kind => "sequence";

    /// <inheritdoc />
    public override void Seal()
    {
        List<Node<T>> grouped = [];
        List<FixedNode<T>> run = [];
        for (int index = 0; index < parts.Count; index++)
        {
            Node<T> part = parts[index];
            part.Seal();
            if (part.IsOpenEnded && index < parts.Count - 1)
            {
                throw new InvalidOperationException($"{part.Name} takes everything that is left, so nothing can follow it.");
            }

            if (part is FixedNode<T> field)
            {
                run.Add(field);
                continue;
            }

            Flush();
            grouped.Add(part);
        }

        Flush();
        nodes = [.. grouped];
        fixedSize = 0;
        foreach (Node<T> node in nodes)
        {
            fixedSize += node.FixedSize;
        }

        openEnded = nodes.Length > 0 && nodes[^1].IsOpenEnded;
        needsReading = nodes.Any(node => node.NeedsReading);

        void Flush()
        {
            if (run.Count > 0)
            {
                BlockNode<T> block = new([.. run]);
                block.Seal();
                grouped.Add(block);
                run.Clear();
            }
        }
    }

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        int size = 0;
        int index = 0;
        try
        {
            for (; index < nodes.Length; index++)
            {
                size = checked(size + nodes[index].Measure(value, keys));
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, nodes[index].IsBoundary))
        {
            throw BinaryErrors.Name(exception, nodes[index].Name, null);
        }

        return size;
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        foreach (Node<T> node in nodes)
        {
            position = node.Write(value, output, position, keys);
        }

        return position;
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        int index = 0;
        int start = position;
        try
        {
            for (; index < nodes.Length; index++)
            {
                start = position;
                nodes[index].Read(target, input, ref position, keys);
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, nodes[index].IsBoundary))
        {
            throw BinaryErrors.Name(exception, nodes[index].Name, start);
        }
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        int index = 0;
        int start = position;
        try
        {
            for (; index < nodes.Length; index++)
            {
                start = position;
                nodes[index].Skip(input, ref position, keys);
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, nodes[index].IsBoundary))
        {
            throw BinaryErrors.Name(exception, nodes[index].Name, start);
        }
    }

    /// <inheritdoc />
    public override void Describe(StringBuilder text, int depth, ref int? offset)
    {
        foreach (Node<T> node in nodes)
        {
            node.Describe(text, depth, ref offset);
        }
    }
}
