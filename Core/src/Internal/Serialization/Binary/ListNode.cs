namespace BlueHeighliner.Comlink;

/// <summary>A list of items.</summary>
internal sealed class ListNode<T, TItem>(string name, BinaryProperty<T, IReadOnlyList<TItem>> property, BinarySize count, IBinaryCodec<TItem> item, FieldHandle? countField, bool bigPrefix) : Node<T>(name)
{
    // An item that takes no bytes would let a stated count run on without end.
    private static void Advance(ReadOnlySpan<byte> input, ReadOnlySpan<byte> rest, ref int position)
    {
        int next = input.Length - rest.Length;
        position = next > position ? next : throw new InvalidDataException("An item took no bytes.");
    }

    /// <inheritdoc />
    public override int? FixedSize => count.Kind is BinarySizeKind.Fixed ? item.FixedSize * count.Length : null;

    /// <inheritdoc />
    public override bool IsOpenEnded => count.Kind is BinarySizeKind.Rest;

    /// <inheritdoc />
    public override bool IsBoundary => true;

    /// <inheritdoc />
    protected override string Kind => count.Kind switch
    {
        BinarySizeKind.Fixed => $"list of {count.Length}",
        BinarySizeKind.Prefixed => $"list, {count.Length} byte count",
        BinarySizeKind.Field => "list, count from a field",
        _ => "list to the end"
    };

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        IReadOnlyList<TItem> list = property.Get(value) ?? throw new ArgumentException("A list is required.");
        int size = 0;
        switch (count.Kind)
        {
            case BinarySizeKind.Fixed when list.Count != count.Length:
                throw new ArgumentException($"The list has {list.Count} items, not {count.Length}.");
            case BinarySizeKind.Field when list.Count != keys[countField!.Slot]:
                throw new ArgumentException($"The list has {list.Count} items, but its count field says {keys[countField.Slot]}.");
            case BinarySizeKind.Prefixed:
                size = list.Count <= (1L << (count.Length * 8)) - 1 ? count.Length : throw new ArgumentException($"{list.Count} items do not fit a count of {count.Length} bytes.");
                break;
        }

        int index = 0;
        try
        {
            for (; index < list.Count; index++)
            {
                size = checked(size + item.Measure(list[index] ?? throw new ArgumentException("A list cannot hold null.")));
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, true))
        {
            throw BinaryErrors.Name(exception, $"[{index}]", null);
        }

        return size;
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        IReadOnlyList<TItem> list = property.Get(value);
        if (count.Kind is BinarySizeKind.Prefixed)
        {
            for (int index = 0; index < count.Length; index++)
            {
                output[position + index] = (byte)(list.Count >> (8 * (bigPrefix ? count.Length - 1 - index : index)));
            }

            position += count.Length;
        }

        for (int index = 0; index < list.Count; index++)
        {
            position += item.Commit(list[index], output[position..]);
        }

        return position;
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        long expected = Count(input, ref position, keys);
        List<TItem> list = new((int)Math.Min(expected < 0 ? 0 : expected, input.Length - position));
        int index = 0;
        try
        {
            for (; expected < 0 ? position < input.Length : index < expected; index++)
            {
                ReadOnlySpan<byte> rest = input[position..];
                list.Add(item.Read(ref rest));
                Advance(input, rest, ref position);
            }
        }
        catch (Exception exception) when (BinaryErrors.Names(exception, true))
        {
            throw BinaryErrors.Name(exception, $"[{index}]", position);
        }

        property.Set(target, list);
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        long expected = Count(input, ref position, keys);
        if (item.FixedSize is { } size)
        {
            if (expected < 0 && (input.Length - position) % size != 0)
            {
                throw new InvalidDataException("The data ends within an item.");
            }

            Take(input, ref position, expected < 0 ? input.Length - position : checked(expected * size));
            return;
        }

        for (long index = 0; expected < 0 ? position < input.Length : index < expected; index++)
        {
            ReadOnlySpan<byte> rest = input[position..];
            item.Skip(ref rest);
            Advance(input, rest, ref position);
        }
    }

    private long Count(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        switch (count.Kind)
        {
            case BinarySizeKind.Fixed:
                return count.Length;
            case BinarySizeKind.Field:
                long stated = keys[countField!.Slot];
                return stated >= 0 ? stated : throw new InvalidDataException($"{stated} is not a count.");
            case BinarySizeKind.Prefixed:
                ReadOnlySpan<byte> prefix = Take(input, ref position, count.Length);
                long value = 0;
                for (int index = 0; index < count.Length; index++)
                {
                    value |= (long)prefix[index] << (8 * (bigPrefix ? count.Length - 1 - index : index));
                }

                return value;
            default:
                return -1;
        }
    }
}
