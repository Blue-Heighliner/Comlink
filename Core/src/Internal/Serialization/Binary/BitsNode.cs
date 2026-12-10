namespace BlueHeighliner.Comlink;

/// <summary>A group of bytes divided into bit fields. A group of up to 8 bytes is handled as one number; a larger one a byte at a time.</summary>
internal sealed class BitsNode<T>(string name, int size, BitEndianness endianness, BitField<T>[] fields) : FixedNode<T>(name, size)
{
    private readonly bool big = endianness is BitEndianness.Big;

    /// <inheritdoc />
    public override bool NeedsReading => fields.Any(bit => bit.IsReferenced);

    /// <inheritdoc />
    protected override string Kind => $"bits, {(big ? "most" : "least")} significant first";

    /// <inheritdoc />
    public override void MeasureField(T value, Span<long> keys)
    {
        foreach (BitField<T> field in fields)
        {
            try
            {
                field.Get(value, keys);
            }
            catch (Exception exception) when (BinaryErrors.Names(exception, false))
            {
                throw BinaryErrors.Name(exception, field.Name, null);
            }
        }
    }

    /// <inheritdoc />
    public override void WriteField(T value, Span<byte> bytes, Span<long> keys)
    {
        if (Size > 8)
        {
            bytes.Clear();
            foreach (BitField<T> field in fields)
            {
                Put(bytes, field.Offset, field.Width, field.Get(value, keys));
            }

            return;
        }

        ulong group = 0;
        foreach (BitField<T> field in fields)
        {
            group |= field.Get(value, keys) << Shift(field);
        }

        for (int index = 0; index < bytes.Length; index++)
        {
            bytes[index] = (byte)(group >> (8 * (big ? bytes.Length - 1 - index : index)));
        }
    }

    /// <inheritdoc />
    public override void ReadField(T target, ReadOnlySpan<byte> bytes, Span<long> keys)
    {
        ulong group = Size > 8 ? 0 : Load(bytes);
        foreach (BitField<T> field in fields)
        {
            field.Set(target, Extract(bytes, group, field), keys);
        }
    }

    /// <inheritdoc />
    public override void SkipField(ReadOnlySpan<byte> bytes, Span<long> keys)
    {
        ulong group = Size > 8 ? 0 : Load(bytes);
        foreach (BitField<T> field in fields)
        {
            field.Keep(Extract(bytes, group, field), keys);
        }
    }

    /// <inheritdoc />
    public override void Describe(StringBuilder text, int depth, ref int? offset)
    {
        int? start = offset;
        base.Describe(text, depth, ref offset);
        foreach (BitField<T> field in fields)
        {
            string at = start?.ToString(CultureInfo.InvariantCulture) ?? "*";
            text.Append($"{at,6} {string.Empty,6}  ").Append(' ', (depth + 1) * 2).Append(field.Name).Append("  bits ").Append(field.Offset).Append('+').AppendLine(field.Width.ToString(CultureInfo.InvariantCulture));
        }
    }

    private int Shift(BitField<T> field) => big ? (Size * 8) - field.Offset - field.Width : field.Offset;

    private ulong Load(ReadOnlySpan<byte> bytes)
    {
        ulong group = 0;
        for (int index = 0; index < bytes.Length; index++)
        {
            group |= (ulong)bytes[index] << (8 * (big ? bytes.Length - 1 - index : index));
        }

        return group;
    }

    private ulong Extract(ReadOnlySpan<byte> bytes, ulong group, BitField<T> field)
        => Size > 8 ? Pick(bytes, field.Offset, field.Width) : (group >> Shift(field)) & field.Mask;

    private void Put(Span<byte> bytes, int offset, int width, ulong value)
    {
        for (int done = 0; done < width;)
        {
            int used = (offset + done) % 8;
            int take = Math.Min(8 - used, width - done);
            ulong chunk = (value >> (big ? width - done - take : done)) & ((1UL << take) - 1);
            bytes[(offset + done) / 8] |= (byte)(chunk << (big ? 8 - used - take : used));
            done += take;
        }
    }

    private ulong Pick(ReadOnlySpan<byte> bytes, int offset, int width)
    {
        ulong value = 0;
        for (int done = 0; done < width;)
        {
            int used = (offset + done) % 8;
            int take = Math.Min(8 - used, width - done);
            ulong chunk = (ulong)(bytes[(offset + done) / 8] >> (big ? 8 - used - take : used)) & ((1UL << take) - 1);
            value |= chunk << (big ? width - done - take : done);
            done += take;
        }

        return value;
    }
}
