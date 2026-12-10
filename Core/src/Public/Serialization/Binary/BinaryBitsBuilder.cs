namespace BlueHeighliner.Comlink;

/// <summary>States the bit fields of a group, one after another.</summary>
/// <typeparam name="T">The type being laid out.</typeparam>
public interface IBinaryBitsBuilder<T>
    where T : class
{
    /// <summary>One bit, set for <see langword="true"/>.</summary>
    /// <param name="property">Selects the property.</param>
    IBinaryField<bool> Flag(Expression<Func<T, bool>> property);

    /// <summary>An unsigned integer.</summary>
    /// <param name="property">Selects the property.</param>
    /// <param name="bits">How many bits it takes, 1 to 64 and no more than the property holds.</param>
    IBinaryField<TValue> UInt<TValue>(Expression<Func<T, TValue>> property, int bits)
        where TValue : struct, System.Numerics.IBinaryInteger<TValue>;

    /// <summary>A two's complement signed integer.</summary>
    /// <param name="property">Selects the property, of a signed type.</param>
    /// <param name="bits">How many bits it takes, 1 to 64 and no more than the property holds.</param>
    IBinaryField<TValue> Int<TValue>(Expression<Func<T, TValue>> property, int bits)
        where TValue : struct, System.Numerics.IBinaryInteger<TValue>;

    /// <summary>An enum member, as its underlying value, unsigned.</summary>
    /// <param name="property">Selects the property.</param>
    /// <param name="bits">How many bits it takes.</param>
    IBinaryField<TEnum> Enum<TEnum>(Expression<Func<T, TEnum>> property, int bits)
        where TEnum : struct, Enum;

    /// <summary>Bits with no meaning: written as zero and passed over on read.</summary>
    /// <param name="bits">How many bits.</param>
    void Reserved(int bits);
}
