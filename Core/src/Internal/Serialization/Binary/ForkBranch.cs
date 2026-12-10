namespace BlueHeighliner.Comlink;

/// <summary>One part a fork can choose.</summary>
internal sealed class ForkBranch<T>
{
    /// <summary>What chooses it, for a description.</summary>
    public required string Label { get; init; }

    /// <summary>Its layout.</summary>
    public required SequenceNode<T> Body { get; init; }

    /// <summary>The nullable properties it lays out.</summary>
    public required List<OptionalProperty<T>> Optionals { get; init; }
}
