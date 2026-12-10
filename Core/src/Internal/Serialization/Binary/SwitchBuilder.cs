namespace BlueHeighliner.Comlink;

/// <summary>Collects the cases of a switch.</summary>
internal sealed class SwitchBuilder<T, TKey> : IBinarySwitchBuilder<T, TKey>
    where T : class
{
    /// <summary>The cases in the order stated.</summary>
    public List<(TKey Key, Action<IBinaryFormatBuilder<T>> Define)> Cases { get; } = [];

    /// <summary>The part for any other value.</summary>
    public Action<IBinaryFormatBuilder<T>>? Otherwise { get; private set; }

    /// <inheritdoc />
    public IBinarySwitchBuilder<T, TKey> Case(TKey key, Action<IBinaryFormatBuilder<T>> define)
    {
        ArgumentNullException.ThrowIfNull(define);
        Cases.Add((key, define));
        return this;
    }

    /// <inheritdoc />
    public void Default(Action<IBinaryFormatBuilder<T>> define)
    {
        ArgumentNullException.ThrowIfNull(define);
        Otherwise = Otherwise is null ? define : throw new InvalidOperationException("A switch has one default.");
    }
}
