namespace BlueHeighliner.Comlink;

/// <summary>
/// The binary layout of a type, stated once and used to write, read and skip it. A format is compiled when it is defined, never changes afterwards, and is safe to use from any number of threads.
/// A format is itself a codec, so one format can be a field or a list item of another.
/// </summary>
/// <typeparam name="T">The type the format lays out.</typeparam>
public interface IBinaryFormat<T> : IBinaryCodec<T>
    where T : class
{
    /// <summary>Describes the layout as a table of offsets, sizes and fields, for comparing with a specification. An offset or size that depends on the data is shown as <c>*</c>.</summary>
    /// <returns>The table.</returns>
    string Describe();

    /// <summary>Writes the value. The whole value is checked first, so nothing at all is written when it cannot be written so that it reads back the same.</summary>
    /// <param name="writer">Where to write.</param>
    /// <param name="value">The value.</param>
    /// <param name="repeat">How many times to write it, one unless stated; zero writes nothing.</param>
    /// <exception cref="ArgumentException">A field of the value does not fit its layout or would not read back as it is.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
    void Write(IBufferWriter<byte> writer, T value, int repeat = 1);

    /// <summary>Moves the span past <paramref name="repeat"/> values, reading only what says how long they are.</summary>
    /// <param name="source">The span to move.</param>
    /// <param name="repeat">How many values to skip.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="repeat"/> is negative.</exception>
    /// <exception cref="InvalidDataException">The data ends early or a length in it is wrong; the span is not moved.</exception>
    void Skip(ref ReadOnlySpan<byte> source, int repeat);
}

/// <summary>Defines binary formats.</summary>
public static class BinaryFormat
{
    /// <summary>Defines and compiles the format of a type. Every public property with a setter must be mapped by a field or ignored.</summary>
    /// <typeparam name="T">The type, a class with a public parameterless constructor.</typeparam>
    /// <param name="define">States the fields in the order they are laid out.</param>
    /// <returns>The format.</returns>
    /// <exception cref="InvalidOperationException">The definition is not one that can be written and read consistently.</exception>
    public static IBinaryFormat<T> Define<T>(Action<IBinaryFormatBuilder<T>> define)
        where T : class
        => BinaryPlan<T>.Build(define);
}
