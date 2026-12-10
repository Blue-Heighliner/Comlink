namespace BlueHeighliner.Comlink;

/// <summary>A mapped property, read and set through delegates made once, as the type its field writes.</summary>
/// <typeparam name="T">The type that has the property.</typeparam>
/// <typeparam name="TWire">The type of the field.</typeparam>
internal sealed class BinaryProperty<T, TWire>
{
    /// <summary>The property's name.</summary>
    public required string Name { get; init; }

    /// <summary>Whether reading the property can refuse, because it is null where the field needs a value.</summary>
    public bool CanRefuse { get; init; }

    /// <summary>Reads the property.</summary>
    public required Func<T, TWire> Get { get; init; }

    /// <summary>Sets the property.</summary>
    public required Action<T, TWire> Set { get; init; }
}
