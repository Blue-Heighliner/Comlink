namespace BlueHeighliner.Comlink;

/// <summary>Makes the codec of an enum, whose underlying type is only known at run time.</summary>
internal static class EnumCodecs
{
    /// <summary>The codec of <typeparamref name="TEnum"/>.</summary>
    /// <param name="endianness">The byte order.</param>
    public static IBinaryCodec<TEnum> Create<TEnum>(ByteEndianness endianness)
        where TEnum : struct, Enum
        => (IBinaryCodec<TEnum>)Activator.CreateInstance(typeof(EnumCodec<,>).MakeGenericType(typeof(TEnum), System.Enum.GetUnderlyingType(typeof(TEnum))), endianness)!;
}
