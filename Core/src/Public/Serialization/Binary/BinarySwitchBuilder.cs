namespace BlueHeighliner.Comlink;

/// <summary>States the parts a field chooses between.</summary>
/// <typeparam name="T">The type being laid out.</typeparam>
/// <typeparam name="TKey">The type of the field that chooses.</typeparam>
public interface IBinarySwitchBuilder<T, TKey>
    where T : class
{
    /// <summary>The part laid out when the field has this value.</summary>
    /// <param name="key">The value.</param>
    /// <param name="define">States the part.</param>
    IBinarySwitchBuilder<T, TKey> Case(TKey key, Action<IBinaryFormatBuilder<T>> define);

    /// <summary>The part laid out for any other value. Without it another value is an error.</summary>
    /// <param name="define">States the part.</param>
    void Default(Action<IBinaryFormatBuilder<T>> define);
}
