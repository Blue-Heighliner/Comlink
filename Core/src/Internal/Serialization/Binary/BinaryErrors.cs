namespace BlueHeighliner.Comlink;

/// <summary>Names the field an error of a format came from.</summary>
internal static class BinaryErrors
{
    private static string Marker { get; } = "BinaryField";

    /// <summary>Whether the error is about data or a value, and does not name a field yet or crosses into the format that holds the one it names.</summary>
    /// <param name="exception">The error.</param>
    /// <param name="boundary">Whether the field holds a format or items of its own.</param>
    public static bool Names(Exception exception, bool boundary)
        => exception is ArgumentException or InvalidDataException or OverflowException && (boundary || !exception.Data.Contains(Marker));

    /// <summary>The error with the field's name in front.</summary>
    /// <param name="exception">The error.</param>
    /// <param name="name">The field.</param>
    /// <param name="position">Where in the data a read failed, or <see langword="null"/> for a write.</param>
    public static Exception Name(Exception exception, string name, int? position)
    {
        Exception named = position is { } at
            ? new InvalidDataException($"{name} at byte {at}: {exception.Message}", exception)
            : new ArgumentException($"{name}: {exception.Message}", exception);
        named.Data[Marker] = true;
        return named;
    }
}
