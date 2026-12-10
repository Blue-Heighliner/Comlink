namespace BlueHeighliner.Comlink;

/// <summary>Extensions for codecs used inside a format.</summary>
internal static class BinaryCodecExtensions
{
    extension<TValue>(IBinaryCodec<TValue> codec)
    {
        /// <summary>Writes a value the codec has already measured, without checking it again when the codec is the engine's own.</summary>
        /// <param name="value">The value.</param>
        /// <param name="destination">Where to write.</param>
        /// <returns>The number of bytes written.</returns>
        public int Commit(TValue value, Span<byte> destination)
            => codec is IMeasuredCodec<TValue> measured ? measured.WriteMeasured(value, destination) : codec.Write(value, destination);
    }
}
