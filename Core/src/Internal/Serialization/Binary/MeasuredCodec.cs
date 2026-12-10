namespace BlueHeighliner.Comlink;

/// <summary>A codec of the engine's own, which can write a value already checked by <see cref="IBinaryCodec{TValue}.Measure"/> without checking it again.</summary>
/// <typeparam name="TValue">The type of the value.</typeparam>
internal interface IMeasuredCodec<TValue> : IBinaryCodec<TValue>
{
    /// <summary>Writes a measured value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="destination">Where to write.</param>
    /// <returns>The number of bytes written.</returns>
    int WriteMeasured(TValue value, Span<byte> destination);
}
