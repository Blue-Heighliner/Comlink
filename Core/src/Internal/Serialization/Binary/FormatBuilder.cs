namespace BlueHeighliner.Comlink;

/// <summary>
/// Collects the parts of a format, or of one part of it, and refuses a definition that could not be written and read consistently. A property can be mapped only once on any path through the layout, and a field
/// can only be depended on where it is certain to have been read.
/// </summary>
internal sealed class FormatBuilder<T> : IBinaryFormatBuilder<T>
    where T : class
{
    private static string Name(string part) => $"{typeof(T).Name}.{part}";

    private static Func<T, bool> IsSet(PropertyInfo property)
    {
        ParameterExpression target = Expression.Parameter(typeof(T));
        Expression value = Expression.Property(target, property);
        Expression none = Expression.Constant(null, property.PropertyType);
        Expression set = property.PropertyType.IsValueType ? Expression.NotEqual(value, none) : Expression.ReferenceNotEqual(value, none);
        return Expression.Lambda<Func<T, bool>>(set, target).Compile();
    }

    private readonly BuildState state;
    private readonly HashSet<string> mapped;
    private readonly HashSet<FieldHandle> visible;
    private readonly List<OptionalProperty<T>> optionals;
    private readonly List<Node<T>> nodes = [];
    private readonly bool conditional;
    private Encoding encoding;
    private ByteEndianness endianness;

    /// <summary>Starts a definition.</summary>
    public FormatBuilder()
        : this(new(), [], [], [], false, Encoding.UTF8, ByteEndianness.Big)
    {
    }

    private FormatBuilder(BuildState state, HashSet<string> mapped, HashSet<FieldHandle> visible, List<OptionalProperty<T>> optionals, bool conditional, Encoding encoding, ByteEndianness endianness)
    {
        this.state = state;
        this.mapped = mapped;
        this.visible = visible;
        this.optionals = optionals;
        this.conditional = conditional;
        this.encoding = encoding;
        this.endianness = endianness;
    }

    /// <summary>Checks that every property is accounted for and compiles the parts.</summary>
    public (SequenceNode<T> Root, int KeyCount) Build()
    {
        string[] missing = [.. typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.SetMethod is { IsPublic: true } && property.GetIndexParameters().Length is 0)
            .Select(property => property.Name)
            .Where(name => !mapped.Contains(name) && !state.Ignored.Contains(name))];
        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"Every property of {typeof(T).Name} needs a field or to be ignored; these have neither: {string.Join(", ", missing)}.");
        }

        SequenceNode<T> root = new(typeof(T).Name, nodes);
        root.Seal();
        return (root, state.KeyCount);
    }

    /// <inheritdoc />
    public void Defaults(Encoding? encoding = null, ByteEndianness? endianness = null)
    {
        this.encoding = encoding ?? this.encoding;
        this.endianness = Order(endianness);
    }

    /// <inheritdoc />
    public void Ignore<TValue>(Expression<Func<T, TValue>> property)
    {
        string name = BinaryProperties.Select(property).Name;
        if (mapped.Contains(name))
        {
            throw new InvalidOperationException($"{name} cannot be both mapped and ignored.");
        }

        state.Ignored.Add(name);
    }

    /// <inheritdoc />
    public IBinaryField<bool> Bool(Expression<Func<T, bool?>> property) => Field(property, new BoolCodec(), "bool");

    /// <inheritdoc />
    public IBinaryField<byte> Byte(Expression<Func<T, byte?>> property) => Integer<byte, byte?>(property, null, "byte");

    /// <inheritdoc />
    public IBinaryField<sbyte> SByte(Expression<Func<T, sbyte?>> property) => Integer<sbyte, sbyte?>(property, null, "sbyte");

    /// <inheritdoc />
    public IBinaryField<short> Int16(Expression<Func<T, short?>> property, ByteEndianness? endianness = null) => Integer<short, short?>(property, endianness, "int16");

    /// <inheritdoc />
    public IBinaryField<ushort> UInt16(Expression<Func<T, ushort?>> property, ByteEndianness? endianness = null) => Integer<ushort, ushort?>(property, endianness, "uint16");

    /// <inheritdoc />
    public IBinaryField<int> Int32(Expression<Func<T, int?>> property, ByteEndianness? endianness = null) => Integer<int, int?>(property, endianness, "int32");

    /// <inheritdoc />
    public IBinaryField<uint> UInt32(Expression<Func<T, uint?>> property, ByteEndianness? endianness = null) => Integer<uint, uint?>(property, endianness, "uint32");

    /// <inheritdoc />
    public IBinaryField<long> Int64(Expression<Func<T, long?>> property, ByteEndianness? endianness = null) => Integer<long, long?>(property, endianness, "int64");

    /// <inheritdoc />
    public IBinaryField<ulong> UInt64(Expression<Func<T, ulong?>> property, ByteEndianness? endianness = null) => Integer<ulong, ulong?>(property, endianness, "uint64");

    /// <inheritdoc />
    public IBinaryField<Int128> Int128(Expression<Func<T, Int128?>> property, ByteEndianness? endianness = null) => Integer<Int128, Int128?>(property, endianness, "int128");

    /// <inheritdoc />
    public IBinaryField<UInt128> UInt128(Expression<Func<T, UInt128?>> property, ByteEndianness? endianness = null) => Integer<UInt128, UInt128?>(property, endianness, "uint128");

    /// <inheritdoc />
    public IBinaryField<Half> Half(Expression<Func<T, Half?>> property, ByteEndianness? endianness = null) => Field(property, new HalfCodec(Order(endianness)), "half");

    /// <inheritdoc />
    public IBinaryField<float> Single(Expression<Func<T, float?>> property, ByteEndianness? endianness = null) => Field(property, new SingleCodec(Order(endianness)), "single");

    /// <inheritdoc />
    public IBinaryField<double> Double(Expression<Func<T, double?>> property, ByteEndianness? endianness = null) => Field(property, new DoubleCodec(Order(endianness)), "double");

    /// <inheritdoc />
    public IBinaryField<TEnum> Enum<TEnum>(Expression<Func<T, TEnum?>> property, ByteEndianness? endianness = null)
        where TEnum : struct, Enum
        => Field(property, EnumCodecs.Create<TEnum>(Order(endianness)), $"enum {typeof(TEnum).Name}");

    /// <inheritdoc />
    public void Text(Expression<Func<T, string?>> property, BinarySize length, char pad = ' ', char? empty = null, Encoding? encoding = null, bool lossy = false)
        => Sized(property, SizedCodecs.Text(Checked(length), pad, empty, encoding ?? this.encoding, endianness, lossy), length, "text", lossy);

    /// <inheritdoc />
    public IBinaryField<int> NumberText(Expression<Func<T, int?>> property, BinarySize length, char? empty = null, Encoding? encoding = null)
    {
        SizedCodec<int?> codec = SizedCodecs.Number(Checked(length), empty, encoding ?? this.encoding, endianness);
        if (empty is null && length.Kind is not BinarySizeKind.Field)
        {
            return Field(property, new RequiredCodec<int, int?>(codec, value => value, value => value.GetValueOrDefault()), "number text");
        }

        Sized(property, codec, length, "number text", false);
        return new FieldHandle<int>();
    }

    /// <inheritdoc />
    public void DateText(Expression<Func<T, DateTime?>> property, string format, BinarySize? length = null, char pad = ' ', char? empty = null, bool includeTimezone = false, Encoding? encoding = null, bool lossy = false)
    {
        SizedCodec<DateTime?> codec = SizedCodecs.Date(format, length is null ? null : Checked(length), pad, empty, includeTimezone, encoding ?? this.encoding, endianness, lossy);
        Sized(property, codec, length, $"date text {format}", lossy);
    }

    /// <inheritdoc />
    public void Timestamp<TStorage>(Expression<Func<T, DateTime?>> property, DateTime epoch, TimeSpan? unit = null, ByteEndianness? endianness = null, bool lossy = false)
        where TStorage : unmanaged, System.Numerics.IBinaryInteger<TStorage>
    {
        TimestampCodec<TStorage> codec = new(epoch, unit, Order(endianness), lossy);
        PropertyInfo info = BinaryProperties.Select(property);
        Map(info, false, lossy);
        BinaryProperty<T, DateTime> mappedProperty = BinaryProperties.Create<T, DateTime>(info);
        nodes.Add(new ValueNode<T, DateTime>(Name(info.Name), mappedProperty, codec, null, false, false, $"timestamp {typeof(TStorage).Name}"));
    }

    /// <inheritdoc />
    public void Constant(params ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            throw new InvalidOperationException("A constant needs at least one byte.");
        }

        nodes.Add(new ConstantNode<T>(Name("constant"), bytes.ToArray()));
    }

    /// <inheritdoc />
    public void Reserved(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        nodes.Add(new ReservedNode<T>(Name("reserved"), count));
    }

    /// <inheritdoc />
    public void Bits(int bytes, BitEndianness endianness, Action<IBinaryBitsBuilder<T>> define)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytes);
        ArgumentNullException.ThrowIfNull(define);
        if (endianness is not (BitEndianness.Big or BitEndianness.Little))
        {
            throw new ArgumentOutOfRangeException(nameof(endianness), endianness, "The bit order is not known.");
        }

        BitsBuilder<T> builder = new(this);
        define(builder);
        if (builder.Width != bytes * 8L)
        {
            throw new InvalidOperationException($"The bit fields take {builder.Width} bits, not the {bytes * 8L} of their group; reserve the rest.");
        }

        nodes.Add(new BitsNode<T>(Name("bits"), bytes, endianness, [.. builder.Fields]));
    }

    /// <inheritdoc />
    public void Value<TValue>(Expression<Func<T, TValue?>> property, IBinaryCodec<TValue> codec)
    {
        ArgumentNullException.ThrowIfNull(codec);
        PropertyInfo info = BinaryProperties.Select(property);
        Map(info, false, false);
        Add(Name(info.Name), BinaryProperties.Create<T, TValue>(info), codec, null, false, true, "value");
    }

    /// <inheritdoc />
    public void List<TItem>(Expression<Func<T, IReadOnlyList<TItem>?>> property, BinarySize count, IBinaryCodec<TItem> item)
    {
        ArgumentNullException.ThrowIfNull(count);
        ArgumentNullException.ThrowIfNull(item);
        PropertyInfo info = BinaryProperties.Select(property);
        if (count.Kind is BinarySizeKind.Terminated)
        {
            throw new InvalidOperationException($"{info.Name}: the items of a list cannot be ended by a byte.");
        }

        if (item.IsOpenEnded || item.FixedSize is 0)
        {
            throw new InvalidOperationException($"{info.Name}: an item of a list must take some bytes and say where it ends.");
        }

        FieldHandle? countField = count.Kind is BinarySizeKind.Field ? Reference(count.Field) : null;
        Map(info, false, false);
        bool big = Order(count.Endianness) is ByteEndianness.Big;
        nodes.Add(new ListNode<T, TItem>(Name(info.Name), BinaryProperties.CreateList<T, TItem>(info), count, item, countField, big));
    }

    /// <inheritdoc />
    public void Switch<TKey>(IBinaryField<TKey> field, Action<IBinarySwitchBuilder<T, TKey>> cases)
    {
        ArgumentNullException.ThrowIfNull(cases);
        FieldHandle handle = Reference(field);
        SwitchBuilder<T, TKey> builder = new();
        cases(builder);
        Func<TKey, long> toKey = ((FieldHandle<TKey>)handle).ToKey!;
        Func<long, TKey> fromKey = Keys.From<TKey>();
        Dictionary<long, int> choices = [];
        List<(string Label, Action<IBinaryFormatBuilder<T>> Define)> parts = [];
        foreach ((TKey key, Action<IBinaryFormatBuilder<T>> define) in builder.Cases)
        {
            if (!choices.TryAdd(toKey(key), parts.Count))
            {
                throw new InvalidOperationException($"{key} has two cases.");
            }

            parts.Add(($"case {key}", define));
        }

        int otherwise = -1;
        if (builder.Otherwise is { } fallback)
        {
            otherwise = parts.Count;
            parts.Add(("default", fallback));
        }

        Fork(Name("switch"), handle, key => choices.TryGetValue(key, out int index) ? index : otherwise >= 0 ? otherwise : throw new ArgumentException($"{fromKey(key)} has no case."), parts, "switch");
    }

    /// <inheritdoc />
    public void When<TKey>(IBinaryField<TKey> field, Func<TKey, bool> condition, Action<IBinaryFormatBuilder<T>> define)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(define);
        FieldHandle handle = Reference(field);
        Func<long, TKey> fromKey = Keys.From<TKey>();
        Fork(Name("when"), handle, key => condition(fromKey(key)) ? 0 : -1, [("when", define)], "optional");
    }

    /// <inheritdoc />
    public void When(IBinaryField<bool> field, Action<IBinaryFormatBuilder<T>> define) => When(field, value => value, define);

    /// <inheritdoc />
    public void OneOf<TBase, TTag>(Expression<Func<T, TBase?>> property, Action<IBinaryOneOfBuilder<TBase, TTag>> cases)
        where TBase : class
        where TTag : unmanaged, System.Numerics.IBinaryInteger<TTag>
    {
        ArgumentNullException.ThrowIfNull(cases);
        PropertyInfo info = BinaryProperties.Select(property);
        OneOfBuilder<TBase, TTag> builder = new();
        cases(builder);
        if (builder.Types.Count is 0)
        {
            throw new InvalidOperationException($"{info.Name} needs at least one type.");
        }

        Map(info, false, false);
        nodes.Add(new OneOfNode<T, TBase, TTag>(Name(info.Name), BinaryProperties.Create<T, TBase>(info), builder.Types, builder.Tags, endianness));
    }

    /// <inheritdoc />
    public void Checksum<TValue>(BinaryChecksum<TValue> compute, ByteEndianness? endianness = null)
        where TValue : unmanaged, System.Numerics.IBinaryInteger<TValue>
    {
        ArgumentNullException.ThrowIfNull(compute);
        nodes.Add(new ChecksumNode<T, TValue>(Name("checksum"), compute, Order(endianness)));
    }

    /// <inheritdoc />
    public void Section<TPrefix>(Action<IBinaryFormatBuilder<T>> define, ByteEndianness? endianness = null)
        where TPrefix : unmanaged, System.Numerics.IBinaryInteger<TPrefix>, System.Numerics.IUnsignedNumber<TPrefix>
    {
        ArgumentNullException.ThrowIfNull(define);
        int prefix = TPrefix.Zero.GetByteCount();
        if (prefix is not (1 or 2 or 4))
        {
            throw new InvalidOperationException("A length is a byte, a ushort or a uint.");
        }

        // A section is always there, so what it maps and states counts as part of this level.
        FormatBuilder<T> body = new(state, mapped, visible, optionals, conditional, encoding, this.endianness);
        define(body);
        nodes.Add(new SectionNode<T>(Name("section"), new(Name("section"), body.nodes), prefix, Order(endianness) is ByteEndianness.Big));
    }

    /// <summary>Maps the property of a bit field.</summary>
    public (string Name, BinaryProperty<T, TValue> Property, FieldHandle<TValue> Handle) MapBits<TValue>(Expression<Func<T, TValue>> property)
    {
        PropertyInfo info = BinaryProperties.Select(property);
        Map(info, false, false);
        FieldHandle<TValue> handle = new();
        visible.Add(handle);
        return (Name(info.Name), BinaryProperties.Create<T, TValue>(info), handle);
    }

    private ByteEndianness Order(ByteEndianness? stated)
    {
        ByteEndianness order = stated ?? endianness;
        return order is ByteEndianness.Big or ByteEndianness.Little ? order : throw new ArgumentOutOfRangeException(nameof(stated), order, "The byte order is not known.");
    }

    private BinarySize Checked(BinarySize length)
    {
        ArgumentNullException.ThrowIfNull(length);
        if (length.Kind is BinarySizeKind.Field)
        {
            Reference(length.Field);
        }

        return length;
    }

    private FieldHandle Reference(object? field)
    {
        if (field is not FieldHandle handle || !visible.Contains(handle) || !handle.CanBeKey)
        {
            throw new InvalidOperationException("Only an earlier boolean, integer or enum field of this format, one that is certain to be there, can be depended on.");
        }

        if (handle.Slot < 0)
        {
            handle.Slot = state.KeyCount++;
        }

        return handle;
    }

    private void Map(PropertyInfo property, bool acceptsNone, bool lossy)
    {
        if (state.Ignored.Contains(property.Name) || !mapped.Add(property.Name))
        {
            throw new InvalidOperationException($"{property.Name} is mapped twice, or is also ignored.");
        }

        if (!BinaryProperties.IsNullable(property))
        {
            return;
        }

        if (!acceptsNone && !conditional)
        {
            throw new InvalidOperationException($"{property.Name} can be null, so it needs an empty character or to be part of a condition.");
        }

        if (!lossy)
        {
            optionals.Add(new(property.Name, IsSet(property)));
        }
    }

    private IBinaryField<TValue> Integer<TValue, TSelected>(Expression<Func<T, TSelected>> property, ByteEndianness? stated, string kind)
        where TValue : unmanaged, System.Numerics.IBinaryInteger<TValue>
        => Field<TValue, TSelected>(property, new IntegerCodec<TValue>(Order(stated)), kind);

    private IBinaryField<TValue> Field<TValue>(Expression<Func<T, TValue?>> property, IBinaryCodec<TValue> codec, string kind)
        where TValue : struct
        => Field<TValue, TValue?>(property, codec, kind);

    private IBinaryField<TValue> Field<TValue, TSelected>(Expression<Func<T, TSelected>> property, IBinaryCodec<TValue> codec, string kind)
    {
        PropertyInfo info = BinaryProperties.Select(property);
        Map(info, false, false);
        FieldHandle<TValue> handle = new();
        visible.Add(handle);
        Add(Name(info.Name), BinaryProperties.Create<T, TValue>(info), codec, handle, false, false, kind);
        return handle;
    }

    private void Sized<TValue, TSelected>(Expression<Func<T, TSelected>> property, SizedCodec<TValue> codec, BinarySize? length, string kind, bool lossy)
    {
        PropertyInfo info = BinaryProperties.Select(property);
        FieldHandle? size = length?.Kind is BinarySizeKind.Field ? Reference(length.Field) : null;
        Map(info, codec.AcceptsNone, lossy);
        BinaryProperty<T, TValue> mappedProperty = BinaryProperties.Create<T, TValue>(info);
        if (size is not null)
        {
            nodes.Add(new FromNode<T, TValue>(Name(info.Name), mappedProperty, codec, size, $"{kind}, length from a field"));
            return;
        }

        Add(Name(info.Name), mappedProperty, codec, null, codec.AcceptsNone, false, kind);
    }

    private void Add<TValue>(string name, BinaryProperty<T, TValue> property, IBinaryCodec<TValue> codec, FieldHandle<TValue>? handle, bool acceptsNone, bool boundary, string kind)
        => nodes.Add(codec.FixedSize is not null
            ? new ValueNode<T, TValue>(name, property, codec, handle, acceptsNone, boundary, kind)
            : new CodecNode<T, TValue>(name, property, codec, handle, boundary, kind));

    private void Fork(string name, FieldHandle field, Func<long, int> choose, List<(string Label, Action<IBinaryFormatBuilder<T>> Define)> parts, string kind)
    {
        List<ForkBranch<T>> branches = [];
        HashSet<string> used = [.. mapped];
        foreach ((string label, Action<IBinaryFormatBuilder<T>> define) in parts)
        {
            FormatBuilder<T> branch = new(state, [.. mapped], [.. visible], [], true, encoding, endianness);
            define(branch);
            used.UnionWith(branch.mapped);
            branches.Add(new() { Label = label, Body = new(name, branch.nodes), Optionals = branch.optionals });
        }

        mapped.UnionWith(used);
        optionals.AddRange(branches.SelectMany(branch => branch.Optionals));
        nodes.Add(new ForkNode<T>(name, field, choose, branches, kind));
    }
}
