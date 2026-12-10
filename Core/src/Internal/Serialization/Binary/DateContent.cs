namespace BlueHeighliner.Comlink;

/// <summary>A UTC date as formatted text.</summary>
internal sealed class DateContent : TextContent<DateTime?>
{
    private static int Capacity { get; } = 128;

    private readonly string format;
    private readonly bool includeTimezone;
    private readonly long? resolution;

    /// <summary>Creates the content of a date format.</summary>
    /// <param name="format">The custom date and time format.</param>
    /// <param name="includeTimezone">Whether a <c>Z</c> follows the date.</param>
    /// <param name="encoding">The encoding.</param>
    /// <param name="lossy">Whether a date that will not read back as it is may be written.</param>
    public DateContent(string format, bool includeTimezone, Encoding encoding, bool lossy)
        : base(encoding, lossy)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        this.format = format;
        this.includeTimezone = includeTimezone;
        DateTime longest = new DateTime(1999, 12, 29, 23, 59, 59, DateTimeKind.Utc).AddTicks(TimeSpan.TicksPerSecond - 1);
        if (!longest.TryFormat(stackalloc char[Capacity - 1], out _, format, CultureInfo.InvariantCulture))
        {
            throw new ArgumentException($"A date format gives at most {Capacity - 1} characters.", nameof(format));
        }

        resolution = Resolution();
    }

    /// <inheritdoc />
    public override int Count(DateTime? value, int? width, char? pad, char? empty, byte? terminator)
    {
        DateTime date = value.GetValueOrDefault();
        if (date.Kind is not DateTimeKind.Utc)
        {
            throw new ArgumentException("The date must be in UTC.");
        }

        // A date in a field the format's own length, of which the format keeps everything down to a unit, needs no text to be checked.
        if (!Lossy && width is { } size && pad is null && empty is null && terminator is null && resolution is { } unit && date.Ticks % unit == 0)
        {
            return size;
        }

        Span<char> characters = stackalloc char[Capacity];
        ReadOnlySpan<char> text = characters[..Format(date, characters)];
        bool exact = Lossy || (resolution is { } step ? date.Ticks % step == 0 : TryParse(text, out DateTime read) && read == date);
        return exact ? Check(text, pad, empty, terminator) : throw new ArgumentException($"{date:O} written as \"{text}\" would not read back as it is.");
    }

    /// <inheritdoc />
    public override int Encode(DateTime? value, int? width, Span<byte> destination)
    {
        Span<char> characters = stackalloc char[Capacity];
        return Encoding.GetBytes(characters[..Format(value.GetValueOrDefault(), characters)], destination);
    }

    /// <inheritdoc />
    public override DateTime? Decode(ReadOnlySpan<byte> content)
    {
        Span<char> buffer = stackalloc char[Capacity];
        ReadOnlySpan<char> text = Characters(content, buffer);
        return TryParse(text, out DateTime date) ? date : throw new InvalidDataException($"\"{text}\" is not a date in the format {format}.");
    }

    private int Format(DateTime date, Span<char> characters)
    {
        date.TryFormat(characters, out int length, format, CultureInfo.InvariantCulture);
        if (includeTimezone)
        {
            characters[length++] = 'Z';
        }

        return length;
    }

    private bool TryParse(ReadOnlySpan<char> text, out DateTime date)
    {
        if (includeTimezone)
        {
            if (text.Length is 0 || text[^1] is not 'Z')
            {
                date = default;
                return false;
            }

            text = text[..^1];
        }

        return DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out date);
    }

    // A format that keeps the whole date, from the year down to some unit of time, only needs the value to be a whole number of that unit. Any other is checked by reading each value back.
    private long? Resolution()
    {
        DateTime probe = new DateTime(1875, 2, 4, 17, 36, 47, DateTimeKind.Utc).AddTicks(1234567);
        Span<char> characters = stackalloc char[Capacity];
        if (!TryParse(characters[..Format(probe, characters)], out DateTime read))
        {
            return null;
        }

        ReadOnlySpan<long> units = [1, 10, 100, 1000, TimeSpan.TicksPerMillisecond, 100000, 1000000, TimeSpan.TicksPerSecond, TimeSpan.TicksPerMinute, TimeSpan.TicksPerHour, TimeSpan.TicksPerDay];
        foreach (long unit in units)
        {
            if (read.Ticks == probe.Ticks - (probe.Ticks % unit))
            {
                return unit;
            }
        }

        return null;
    }
}
