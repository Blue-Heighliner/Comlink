namespace BlueHeighliner.Comlink;

/// <summary>A field already stated in a format, for a later part of the layout to depend on. Only boolean, integer (up to 64 bits) and enum fields can be depended on.</summary>
/// <typeparam name="TValue">The type of the field.</typeparam>
public interface IBinaryField<TValue>;
