namespace BlueHeighliner.Comlink.Tests.Unit.Public.Serialization.Binary;

/// <summary>The kind of a test report.</summary>
public enum ReportKind : byte
{
    /// <summary>A status.</summary>
    Status = 1,

    /// <summary>A note.</summary>
    Note = 2,

    /// <summary>Nothing more.</summary>
    Empty = 3
}

/// <summary>A signed enum for bit tests.</summary>
public enum Trend
{
    /// <summary>Down.</summary>
    Down = -1,

    /// <summary>Level.</summary>
    Level = 0,

    /// <summary>Up.</summary>
    Up = 1
}

/// <summary>A nested value.</summary>
public sealed record Position
{
    /// <summary>X.</summary>
    public required short X { get; init; }

    /// <summary>Y.</summary>
    public required short Y { get; init; }
}

/// <summary>A report with forks.</summary>
public sealed record Report
{
    /// <summary>Id.</summary>
    public required int Id { get; init; }

    /// <summary>Kind.</summary>
    public required ReportKind Kind { get; init; }

    /// <summary>Urgent.</summary>
    public required bool Urgent { get; init; }

    /// <summary>Priority.</summary>
    public required byte Priority { get; init; }

    /// <summary>Station.</summary>
    public required string Station { get; init; }

    /// <summary>Number, which may be absent.</summary>
    public int? Number { get; init; }

    /// <summary>Sent.</summary>
    public required DateTime Sent { get; init; }

    /// <summary>Created.</summary>
    public required DateTime Created { get; init; }

    /// <summary>Origin.</summary>
    public required Position Origin { get; init; }

    /// <summary>Readings.</summary>
    public required IReadOnlyList<float> Readings { get; init; }

    /// <summary>Code of a status.</summary>
    public byte? Code { get; init; }

    /// <summary>Text of a note.</summary>
    public string? Note { get; init; }

    /// <summary>Not part of the layout.</summary>
    public string Comment { get; set; } = "kept";

    /// <summary>Computed, so never mapped.</summary>
    public int Length => Station.Length;
}

/// <summary>One property of each simple type.</summary>
public sealed record Scalars
{
    /// <summary>Bool.</summary>
    public bool Bool { get; init; }

    /// <summary>Byte.</summary>
    public byte Byte { get; init; }

    /// <summary>SByte.</summary>
    public sbyte SByte { get; init; }

    /// <summary>Int16.</summary>
    public short Int16 { get; init; }

    /// <summary>UInt16.</summary>
    public ushort UInt16 { get; init; }

    /// <summary>Int32.</summary>
    public int Int32 { get; init; }

    /// <summary>UInt32.</summary>
    public uint UInt32 { get; init; }

    /// <summary>Int64.</summary>
    public long Int64 { get; init; }

    /// <summary>UInt64.</summary>
    public ulong UInt64 { get; init; }

    /// <summary>Int128.</summary>
    public Int128 Int128 { get; init; }

    /// <summary>UInt128.</summary>
    public UInt128 UInt128 { get; init; }

    /// <summary>Half.</summary>
    public Half Half { get; init; }

    /// <summary>Single.</summary>
    public float Single { get; init; }

    /// <summary>Double.</summary>
    public double Double { get; init; }
}

/// <summary>A single value of a chosen type.</summary>
public sealed class Box<T>
{
    /// <summary>The value.</summary>
    public T Value { get; set; } = default!;
}

/// <summary>A count and what it counts.</summary>
public sealed class Counted
{
    /// <summary>How many.</summary>
    public byte Count { get; set; }

    /// <summary>Items.</summary>
    public List<ushort> Items { get; set; } = [];

    /// <summary>Name, as long as the count says.</summary>
    public string Name { get; set; } = "";
}

/// <summary>Bit fields.</summary>
public sealed class Flags
{
    /// <summary>Flag.</summary>
    public bool Urgent { get; set; }

    /// <summary>Unsigned.</summary>
    public int Priority { get; set; }

    /// <summary>Enum.</summary>
    public ReportKind Kind { get; set; }

    /// <summary>Signed.</summary>
    public short Offset { get; set; }

    /// <summary>Signed enum.</summary>
    public Trend Trend { get; set; }

    /// <summary>Wide.</summary>
    public ulong Wide { get; set; }
}

/// <summary>A shape.</summary>
public abstract record Shape;

/// <summary>A circle.</summary>
public sealed record Circle : Shape
{
    /// <summary>Radius.</summary>
    public ushort Radius { get; init; }
}

/// <summary>A label.</summary>
public sealed record Label : Shape
{
    /// <summary>Text.</summary>
    public string Text { get; init; } = "";
}
