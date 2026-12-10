namespace BlueHeighliner.Comlink;

/// <summary>Collects the types a value can be.</summary>
internal sealed class OneOfBuilder<TBase, TTag> : IBinaryOneOfBuilder<TBase, TTag>
    where TBase : class
    where TTag : notnull
{
    /// <summary>The tag and layout of each type.</summary>
    public Dictionary<Type, (TTag Tag, IBinaryCodec<TBase> Codec)> Types { get; } = [];

    /// <summary>The type and layout of each tag.</summary>
    public Dictionary<TTag, (Type Type, IBinaryCodec<TBase> Codec)> Tags { get; } = [];

    /// <inheritdoc />
    public IBinaryOneOfBuilder<TBase, TTag> Case<TDerived>(TTag tag, IBinaryCodec<TDerived> codec)
        where TDerived : TBase
    {
        ArgumentNullException.ThrowIfNull(codec);
        DerivedCodec<TBase, TDerived> derived = new(codec);
        if (!Types.TryAdd(typeof(TDerived), (tag, derived)) || !Tags.TryAdd(tag, (typeof(TDerived), derived)))
        {
            throw new InvalidOperationException($"The tag {tag} or the type {typeof(TDerived).Name} is stated twice.");
        }

        return this;
    }
}
