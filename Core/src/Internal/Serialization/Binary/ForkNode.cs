namespace BlueHeighliner.Comlink;

/// <summary>Parts of which the value of an earlier field chooses at most one.</summary>
internal sealed class ForkNode<T>(string name, FieldHandle field, Func<long, int> choose, List<ForkBranch<T>> branches, string kind) : Node<T>(name)
{
    private OptionalProperty<T>[][] absent = [];

    /// <inheritdoc />
    public override bool IsOpenEnded => branches.Any(branch => branch.Body.IsOpenEnded);

    /// <inheritdoc />
    public override bool NeedsReading => branches.Any(branch => branch.Body.NeedsReading);

    /// <inheritdoc />
    protected override string Kind => kind;

    /// <inheritdoc />
    public override void Seal()
    {
        foreach (ForkBranch<T> branch in branches)
        {
            branch.Body.Seal();
        }

        // For each branch, and last for choosing none, the properties of the other branches that it leaves unwritten.
        IEnumerable<OptionalProperty<T>> all = branches.SelectMany(branch => branch.Optionals).DistinctBy(optional => optional.Name);
        absent =
        [
            .. branches.Select(branch => all.Where(optional => branch.Optionals.All(own => own.Name != optional.Name)).ToArray()),
            all.ToArray()
        ];
    }

    /// <inheritdoc />
    public override int Measure(T value, Span<long> keys)
    {
        int index = choose(keys[field.Slot]);
        foreach (OptionalProperty<T> optional in absent[index < 0 ? branches.Count : index])
        {
            if (optional.IsSet(value))
            {
                throw new ArgumentException($"{optional.Name} has a value but its part of the layout is not written.");
            }
        }

        return index < 0 ? 0 : branches[index].Body.Measure(value, keys);
    }

    /// <inheritdoc />
    public override int Write(T value, Span<byte> output, int position, Span<long> keys)
    {
        int index = choose(keys[field.Slot]);
        return index < 0 ? position : branches[index].Body.Write(value, output, position, keys);
    }

    /// <inheritdoc />
    public override void Read(T target, ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        int index = Choose(keys);
        if (index >= 0)
        {
            branches[index].Body.Read(target, input, ref position, keys);
        }
    }

    /// <inheritdoc />
    public override void Skip(ReadOnlySpan<byte> input, ref int position, Span<long> keys)
    {
        int index = Choose(keys);
        if (index >= 0)
        {
            branches[index].Body.Skip(input, ref position, keys);
        }
    }

    /// <inheritdoc />
    public override void Describe(StringBuilder text, int depth, ref int? offset)
    {
        int? start = offset;
        foreach (ForkBranch<T> branch in branches)
        {
            int? at = start;
            int? none = null;
            Line(text, depth, ref none, branch.Body.FixedSize, branch.Label, kind);
            branch.Body.Describe(text, depth + 1, ref at);
        }

        offset = null;
    }

    private int Choose(Span<long> keys)
    {
        try
        {
            return choose(keys[field.Slot]);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException(exception.Message, exception);
        }
    }
}
