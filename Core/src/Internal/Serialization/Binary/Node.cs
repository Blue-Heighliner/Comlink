namespace BlueHeighliner.Comlink;

/// <summary>One part of a compiled layout. A value is measured, which checks it, before it is written. Keys hold the values of the fields later parts depend on.</summary>
/// <typeparam name="T">The type laid out.</typeparam>
internal abstract class Node<T>(string name)
{
    /// <summary>The name used in errors and descriptions.</summary>
    public string Name { get; } = name;

    /// <summary>How many bytes the part always takes, if it does.</summary>
    public virtual int? FixedSize => null;

    /// <summary>Whether a read takes everything that is left.</summary>
    public virtual bool IsOpenEnded => false;

    /// <summary>Whether a skip has to read part of the data for the sake of a later part.</summary>
    public virtual bool NeedsReading => false;

    /// <summary>Whether the part holds a format or items of its own, whose errors are named after it too.</summary>
    public virtual bool IsBoundary => false;

    /// <summary>What the part is, for a description.</summary>
    protected abstract string Kind { get; }

    /// <summary>Finishes compiling, once the whole definition is known.</summary>
    public virtual void Seal()
    {
    }

    /// <summary>Checks the value and says how many bytes the part takes.</summary>
    public abstract int Measure(T value, Span<long> keys);

    /// <summary>Writes a measured value.</summary>
    /// <returns>The position after the part.</returns>
    public abstract int Write(T value, Span<byte> output, int position, Span<long> keys);

    /// <summary>Reads the part into the value being built.</summary>
    public abstract void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys);

    /// <summary>Passes over the part.</summary>
    public abstract void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys);

    /// <summary>Adds the part to a description.</summary>
    public virtual void Describe(StringBuilder text, int depth, ref int? offset) => Line(text, depth, ref offset, FixedSize, Name, Kind);

    /// <summary>Adds a line of a description and moves the offset on.</summary>
    protected static void Line(StringBuilder text, int depth, ref int? offset, int? size, string name, string kind)
    {
        string at = offset?.ToString(CultureInfo.InvariantCulture) ?? "*";
        string length = size?.ToString(CultureInfo.InvariantCulture) ?? "*";
        text.Append($"{at,6} {length,6}  ").Append(' ', depth * 2).Append(name).Append("  ").AppendLine(kind);
        offset += size;
        if (size is null)
        {
            offset = null;
        }
    }

    /// <summary>The next bytes of the data.</summary>
    protected static ReadOnlySpan<byte> Take(ReadOnlySpan<byte> input, ref int position, long count)
    {
        if (count > input.Length - position)
        {
            throw new InvalidDataException($"{count} bytes are needed but only {input.Length - position} are left.");
        }

        ReadOnlySpan<byte> taken = input.Slice(position, (int)count);
        position += (int)count;
        return taken;
    }
}
