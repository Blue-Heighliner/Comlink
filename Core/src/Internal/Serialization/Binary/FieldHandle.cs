namespace BlueHeighliner.Comlink;

/// <summary>A field of a format as something later parts can depend on.</summary>
internal abstract class FieldHandle
{
    /// <summary>Where the field's value is kept while a value is processed, or -1 when nothing depends on it.</summary>
    public int Slot { get; set; } = -1;

    /// <summary>Whether parts can depend on a field of this type.</summary>
    public abstract bool CanBeKey { get; }
}

/// <summary>A field of a known type.</summary>
/// <typeparam name="TValue">The type of the field.</typeparam>
internal sealed class FieldHandle<TValue> : FieldHandle, IBinaryField<TValue>
{
    /// <summary>Turns the value into the number kept for it, or <see langword="null"/> when this type cannot be depended on.</summary>
    public Func<TValue, long>? ToKey { get; } = Keys.To<TValue>();

    /// <inheritdoc />
    public override bool CanBeKey => ToKey is not null;

    /// <summary>Notes the value when something depends on it.</summary>
    public void Keep(TValue value, Span<long> keys)
    {
        if (Slot >= 0)
        {
            keys[Slot] = ToKey!(value);
        }
    }
}
