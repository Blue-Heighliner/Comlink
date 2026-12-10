namespace BlueHeighliner.Comlink;

/// <summary>One bit field of a group.</summary>
/// <typeparam name="T">The type laid out.</typeparam>
internal abstract class BitField<T>
{
    /// <summary>The name used in errors and descriptions.</summary>
    public required string Name { get; init; }

    /// <summary>The first bit of the field within its group.</summary>
    public required int Offset { get; init; }

    /// <summary>How many bits it takes.</summary>
    public required int Width { get; init; }

    /// <summary>Whether something depends on the field.</summary>
    public virtual bool IsReferenced => false;

    /// <summary>The largest value the bits hold.</summary>
    public ulong Mask => ulong.MaxValue >> (64 - Width);

    /// <summary>The bits of a value, checked to fit, noting its key.</summary>
    public virtual ulong Get(T value, Span<long> keys) => 0;

    /// <summary>Sets the value from its bits, noting its key.</summary>
    public virtual void Set(T target, ulong bits, Span<long> keys)
    {
    }

    /// <summary>Notes the key without a value to set.</summary>
    public virtual void Keep(ulong bits, Span<long> keys)
    {
    }
}

/// <summary>A bit field of a property.</summary>
internal sealed class BitField<T, TValue> : BitField<T>
{
    /// <summary>The property.</summary>
    public required BinaryProperty<T, TValue> Property { get; init; }

    /// <summary>The field as something to depend on.</summary>
    public required FieldHandle<TValue> Handle { get; init; }

    /// <summary>Turns a value into its bits, refusing one that does not fit.</summary>
    public required Func<TValue, ulong> Encode { get; init; }

    /// <summary>Turns bits back into a value.</summary>
    public required Func<ulong, TValue> Decode { get; init; }

    /// <inheritdoc />
    public override bool IsReferenced => Handle.Slot >= 0;

    /// <inheritdoc />
    public override ulong Get(T value, Span<long> keys)
    {
        TValue field = Property.Get(value);
        Handle.Keep(field, keys);
        return Encode(field);
    }

    /// <inheritdoc />
    public override void Set(T target, ulong bits, Span<long> keys)
    {
        TValue value = Decode(bits);
        Property.Set(target, value);
        Handle.Keep(value, keys);
    }

    /// <inheritdoc />
    public override void Keep(ulong bits, Span<long> keys)
    {
        if (IsReferenced)
        {
            Handle.Keep(Decode(bits), keys);
        }
    }
}
