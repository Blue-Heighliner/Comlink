namespace BlueHeighliner.Comlink;

/// <summary>Computes the checksum of a format's data.</summary>
/// <typeparam name="TValue">The integer the checksum is written as.</typeparam>
/// <param name="data">Every byte of the format before the checksum.</param>
/// <returns>The checksum.</returns>
public delegate TValue BinaryChecksum<TValue>(ReadOnlySpan<byte> data);
