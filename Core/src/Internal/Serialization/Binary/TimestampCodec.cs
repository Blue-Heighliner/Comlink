namespace BlueHeighliner.Comlink;

/// <summary>A UTC date as a count of units since an epoch.</summary>
/// <typeparam name="TStorage">The integer written.</typeparam>
internal sealed class TimestampCodec<TStorage> : IMeasuredCodec<DateTime>
    where TStorage : unmanaged, System.Numerics.IBinaryInteger<TStorage>
{
    private readonly DateTime epoch;
    private readonly TimeSpan unit;
    private readonly bool lossy;
    private readonly IntegerCodec<TStorage> storage;

    /// <summary>Creates the codec.</summary>
    /// <param name="epoch">The UTC date counted from.</param>
    /// <param name="unit">What one count is, a second unless stated.</param>
    /// <param name="endianness">The byte order.</param>
    /// <param name="lossy">Whether a date between two counts may be written.</param>
    public TimestampCodec(DateTime epoch, TimeSpan? unit, ByteEndianness endianness, bool lossy)
    {
        if (epoch.Kind is not DateTimeKind.Utc)
        {
            throw new ArgumentException("The epoch must be in UTC.", nameof(epoch));
        }

        this.epoch = epoch;
        this.unit = unit ?? TimeSpan.FromSeconds(1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(this.unit, TimeSpan.Zero, nameof(unit));
        this.lossy = lossy;
        storage = new(endianness);
    }

    /// <inheritdoc />
    public int? FixedSize => storage.FixedSize;

    /// <inheritdoc />
    public int Measure(DateTime value)
    {
        value.ToTimestamp<TStorage>(epoch, unit);
        if (!lossy && (value - epoch).Ticks % unit.Ticks != 0)
        {
            throw new ArgumentException($"{value:O} is between two counts of {unit} since the epoch, so it would not read back as it is.");
        }

        return storage.FixedSize.GetValueOrDefault();
    }

    /// <inheritdoc />
    public int Write(DateTime value, Span<byte> destination)
    {
        Measure(value);
        return WriteMeasured(value, destination);
    }

    /// <inheritdoc />
    public int WriteMeasured(DateTime value, Span<byte> destination) => storage.WriteMeasured(value.ToTimestamp<TStorage>(epoch, unit), destination);

    /// <inheritdoc />
    public DateTime Read(ref ReadOnlySpan<byte> source)
    {
        TStorage count = storage.Read(ref source);
        try
        {
            return count.FromTimestamp(epoch, unit);
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException)
        {
            throw new InvalidDataException($"{count} is not a timestamp in range.", exception);
        }
    }

    /// <inheritdoc />
    public void Skip(ref ReadOnlySpan<byte> source) => storage.Skip(ref source);
}
