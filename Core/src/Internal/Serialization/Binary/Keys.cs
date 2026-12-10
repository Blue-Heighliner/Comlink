namespace BlueHeighliner.Comlink;

/// <summary>Converts the values that parts can depend on to numbers and back, without boxing.</summary>
internal static class Keys
{
    /// <summary>The conversion to a number, or <see langword="null"/> for a type that is not a boolean, an integer of up to 64 bits or an enum.</summary>
    public static Func<TValue, long>? To<TValue>()
        => Type.GetTypeCode(typeof(TValue)) switch
        {
            TypeCode.Boolean or TypeCode.Byte => value => Unsafe.As<TValue, byte>(ref value),
            TypeCode.SByte => value => Unsafe.As<TValue, sbyte>(ref value),
            TypeCode.Int16 => value => Unsafe.As<TValue, short>(ref value),
            TypeCode.UInt16 or TypeCode.Char => value => Unsafe.As<TValue, ushort>(ref value),
            TypeCode.Int32 => value => Unsafe.As<TValue, int>(ref value),
            TypeCode.UInt32 => value => Unsafe.As<TValue, uint>(ref value),
            TypeCode.Int64 => value => Unsafe.As<TValue, long>(ref value),
            TypeCode.UInt64 => value => (long)Unsafe.As<TValue, ulong>(ref value),
            _ => null
        };

    /// <summary>The conversion back from a number.</summary>
    public static Func<long, TValue> From<TValue>()
        => Type.GetTypeCode(typeof(TValue)) switch
        {
            TypeCode.Boolean or TypeCode.Byte or TypeCode.SByte => key =>
            {
                byte value = unchecked((byte)key);
                return Unsafe.As<byte, TValue>(ref value);
            }
            ,
            TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Char => key =>
            {
                ushort value = unchecked((ushort)key);
                return Unsafe.As<ushort, TValue>(ref value);
            }
            ,
            TypeCode.Int32 or TypeCode.UInt32 => key =>
            {
                uint value = unchecked((uint)key);
                return Unsafe.As<uint, TValue>(ref value);
            }
            ,
            _ => key => Unsafe.As<long, TValue>(ref key)
        };
}
