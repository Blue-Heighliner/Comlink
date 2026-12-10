namespace BlueHeighliner.Comlink;

/// <summary>A nullable property, which must be null when the part that lays it out is not written.</summary>
internal sealed record OptionalProperty<T>(string Name, Func<T, bool> IsSet);
