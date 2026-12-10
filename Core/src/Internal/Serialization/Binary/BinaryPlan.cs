namespace BlueHeighliner.Comlink;

/// <summary>A compiled format.</summary>
internal sealed class BinaryPlan<T> : IBinaryFormat<T>, IMeasuredCodec<T>
    where T : class
{
    private static int StackLimit { get; } = 512;

    /// <summary>Compiles a definition.</summary>
    public static BinaryPlan<T> Build(Action<IBinaryFormatBuilder<T>> define)
    {
        ArgumentNullException.ThrowIfNull(define);
        ConstructorInfo constructor = !typeof(T).IsAbstract && typeof(T).GetConstructor(Type.EmptyTypes) is { } found
            ? found
            : throw new InvalidOperationException($"{typeof(T).Name} needs a public parameterless constructor to be read.");
        FormatBuilder<T> builder = new();
        define(builder);
        (SequenceNode<T> root, int keyCount) = builder.Build();

        // The compiler's demand that required properties be set does not apply here; every mapped property is set by the read.
        Func<T> create = Expression.Lambda<Func<T>>(Expression.New(constructor)).Compile();
        return new(create, root, keyCount);
    }

    private static void Complete(int written, int size)
    {
        if (written != size)
        {
            throw new InvalidOperationException($"A codec of the format of {typeof(T).Name} wrote {written} bytes after measuring {size}.");
        }
    }

    private readonly Func<T> create;
    private readonly SequenceNode<T> root;
    private readonly int keyCount;

    private BinaryPlan(Func<T> create, SequenceNode<T> root, int keyCount)
    {
        this.create = create;
        this.root = root;
        this.keyCount = keyCount;
    }

    /// <inheritdoc />
    public int? FixedSize => root.FixedSize;

    /// <inheritdoc />
    public bool IsOpenEnded => root.IsOpenEnded;

    /// <inheritdoc />
    public string Describe()
    {
        StringBuilder text = new();
        text.AppendLine($"offset   size  {typeof(T).Name}");
        int? offset = 0;
        root.Describe(text, 0, ref offset);
        return text.ToString();
    }

    /// <inheritdoc />
    public int Measure(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Span<long> keys = stackalloc long[keyCount];
        return root.Measure(value, keys);
    }

    /// <inheritdoc />
    public int Write(T value, Span<byte> destination)
    {
        int size = Measure(value);
        return destination.Length >= size ? WriteMeasured(value, destination) : throw new ArgumentException($"{size} bytes are needed.", nameof(destination));
    }

    /// <inheritdoc />
    public int WriteMeasured(T value, Span<byte> destination)
    {
        Span<long> keys = stackalloc long[keyCount];

        // The keys parts depend on are noted while measuring.
        if (keyCount > 0)
        {
            root.Measure(value, keys);
        }

        return root.Write(value, destination, 0, keys);
    }

    /// <inheritdoc />
    public void Write(IBufferWriter<byte> writer, T value, int repeat = 1)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(repeat);
        Span<long> keys = stackalloc long[keyCount];
        int size = root.Measure(value, keys);
        if (repeat is 0 || size is 0)
        {
            return;
        }

        if (repeat is 1)
        {
            Complete(root.Write(value, writer.GetSpan(size)[..size], 0, keys), size);
            writer.Advance(size);
            return;
        }

        byte[]? rented = null;
        Span<byte> buffer = size <= StackLimit ? stackalloc byte[StackLimit] : (rented = ArrayPool<byte>.Shared.Rent(size));
        try
        {
            Complete(root.Write(value, buffer[..size], 0, keys), size);
            for (int index = 0; index < repeat; index++)
            {
                writer.Write(buffer[..size]);
            }
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented, clearArray: true);
            }
        }
    }

    /// <inheritdoc />
    public T Read(ref ReadOnlySpan<byte> source)
    {
        T value = create();
        int position = 0;
        Span<long> keys = stackalloc long[keyCount];
        root.Read(value, source, ref position, keys);
        source = source[position..];
        return value;
    }

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source) => Skip(ref source, 1);

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source, int repeat)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(repeat);
        if (root.FixedSize is { } size)
        {
            long total = (long)size * repeat;
            source = total <= source.Length ? source[(int)total..] : throw new InvalidDataException($"{total} bytes are needed but only {source.Length} are left.");
            return;
        }

        ReadOnlySpan<byte> rest = source;
        Span<long> keys = stackalloc long[keyCount];
        for (int index = 0; index < repeat; index++)
        {
            int position = 0;
            root.Skip(rest, ref position, keys);
            if (position is 0)
            {
                // A value that takes no bytes would take none however often it is skipped.
                break;
            }

            rest = rest[position..];
        }

        source = rest;
    }
}
