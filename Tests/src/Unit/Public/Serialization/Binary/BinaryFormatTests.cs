namespace BlueHeighliner.Comlink.Tests.Unit.Public.Serialization.Binary;

/// <summary>Writing, reading and skipping with a defined format.</summary>
public sealed class BinaryFormatTests
{
    private static DateTime Epoch { get; } = new(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static IBinaryFormat<Position> Positions { get; } = BinaryFormat.Define<Position>(f =>
    {
        f.Int16(x => x.X);
        f.Int16(x => x.Y, ByteEndianness.Little);
    });

    private static IBinaryFormat<Report> Reports { get; } = BinaryFormat.Define<Report>(f =>
    {
        f.Constant(0x7E);
        f.Int32(x => x.Id);
        IBinaryField<ReportKind> kind = f.Enum<ReportKind>(x => x.Kind);
        IBinaryField<bool> urgent = default!;
        f.Bits(1, BitEndianness.Big, b =>
        {
            urgent = b.Flag(x => x.Urgent);
            b.UInt(x => x.Priority, 3);
            b.Reserved(4);
        });
        f.Text(x => x.Station, 8);
        f.NumberText(x => x.Number, 4, empty: '-');
        f.DateText(x => x.Sent, "yyyyMMddHHmmss", includeTimezone: true);
        f.Timestamp<uint>(x => x.Created, Epoch);
        f.Reserved(2);
        f.Value(x => x.Origin, Positions);
        f.List(x => x.Readings, BinarySize.Prefixed<ushort>(), BinaryCodec.Single());
        f.Switch(kind, s => s
            .Case(ReportKind.Status, c => c.Byte(x => x.Code))
            .Case(ReportKind.Note, c => c.Text(x => x.Note, BinarySize.Prefixed<byte>()))
            .Case(ReportKind.Empty, _ => { }));
        f.Ignore(x => x.Comment);
    });

    private static Report Status() => new()
    {
        Id = 0x01020304,
        Kind = ReportKind.Status,
        Urgent = true,
        Priority = 5,
        Station = "ALPHA",
        Number = 42,
        Sent = new(2026, 11, 19, 12, 57, 3, DateTimeKind.Utc),
        Created = Epoch.AddSeconds(86401),
        Origin = new() { X = 1, Y = 2 },
        Readings = [1.5f, -2f],
        Code = 9
    };

    private static byte[] Written<T>(IBinaryFormat<T> format, T value, int repeat = 1)
        where T : class
    {
        ArrayBufferWriter<byte> writer = new();
        format.Write(writer, value, repeat);
        return writer.WrittenSpan.ToArray();
    }

    private static T Read<T>(IBinaryFormat<T> format, byte[] data)
        where T : class
    {
        ReadOnlySpan<byte> span = data;
        T value = format.Read(ref span);
        Assert.True(span.IsEmpty);
        return value;
    }

    private static int Skipped<T>(IBinaryFormat<T> format, byte[] data, int repeat = 1)
        where T : class
    {
        ReadOnlySpan<byte> span = data;
        format.Skip(ref span, repeat);
        return data.Length - span.Length;
    }

    private static void RoundTrip<T>(IBinaryFormat<T> format, T value)
        where T : class
    {
        byte[] data = Written(format, value);
        Assert.Equal(data, Written(format, Read(format, data)));
        Assert.Equal(data.Length, Skipped(format, data));
        Assert.Equal(data.Length, format.Measure(value));
    }

    /// <summary>The fields come out in the order stated, laid out as stated.</summary>
    [Fact]
    public void Write_LaysTheFieldsOutInOrder()
    {
        byte[] expected =
        [
            0x7E,
            1, 2, 3, 4,
            1,
            0b1101_0000,
            .. "ALPHA   "u8,
            .. "0042"u8,
            .. "20261119125703Z"u8,
            0, 1, 0x51, 0x81,
            0, 0,
            0, 1, 2, 0,
            0, 2, 0x3F, 0xC0, 0, 0, 0xC0, 0, 0, 0,
            9
        ];

        Assert.Equal(expected, Written(Reports, Status()));
    }

    /// <summary>What was written reads back, ignored properties keeping their initial values, and skipping passes over exactly as much.</summary>
    [Fact]
    public void Read_ReturnsWhatWasWritten()
    {
        Report read = Read(Reports, Written(Reports, Status()));

        Assert.Equivalent(Status(), read, strict: true);
        Assert.Equal(DateTimeKind.Utc, read.Sent.Kind);
        RoundTrip(Reports, Status());
        RoundTrip(Reports, Status() with { Kind = ReportKind.Note, Code = null, Note = "héllo", Number = null, Readings = [] });
        RoundTrip(Reports, Status() with { Kind = ReportKind.Empty, Code = null });
    }

    /// <summary>Repeats write and skip the value that many times, and several read one after another.</summary>
    [Fact]
    public void Repeat_WritesAndSkipsThatMany()
    {
        byte[] one = Written(Reports, Status());
        byte[] three = Written(Reports, Status(), 3);

        Assert.Equal([.. one, .. one, .. one], three);
        Assert.Empty(Written(Reports, Status(), 0));
        Assert.Equal(one.Length * 2, Skipped(Reports, three, 2));
        Assert.Equal(0, Skipped(Reports, three, 0));
        ReadOnlySpan<byte> span = three;
        Reports.Skip(ref span);
        Assert.Equal(42, Reports.Read(ref span).Number);
        Assert.Equal(one.Length, span.Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => Written(Reports, Status(), -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Skipped(Reports, three, -1));
        Assert.Throws<InvalidDataException>(() => Skipped(Reports, three, 4));
    }

    /// <summary>A value too big for the stack or for one of the writer's buffers is written whole.</summary>
    [Fact]
    public void LargeValues_AreWrittenWhole()
    {
        IBinaryFormat<Box<string>> format = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, 2000, '.'));

        byte[] data = Written(format, new() { Value = "AB" }, 3);

        Assert.Equal(6000, data.Length);
        Assert.Equal((byte)'A', data[4000]);
        Assert.Equal(6000, Skipped(format, data, 3));
    }

    /// <summary>Every simple type round-trips in either byte order.</summary>
    [Theory]
    [InlineData(ByteEndianness.Big)]
    [InlineData(ByteEndianness.Little)]
    public void Scalars_RoundTrip(ByteEndianness order)
    {
        IBinaryFormat<Scalars> format = BinaryFormat.Define<Scalars>(f =>
        {
            f.Defaults(endianness: order);
            f.Bool(x => x.Bool);
            f.Byte(x => x.Byte);
            f.SByte(x => x.SByte);
            f.Int16(x => x.Int16);
            f.UInt16(x => x.UInt16);
            f.Int32(x => x.Int32);
            f.UInt32(x => x.UInt32);
            f.Int64(x => x.Int64);
            f.UInt64(x => x.UInt64);
            f.Int128(x => x.Int128);
            f.UInt128(x => x.UInt128);
            f.Half(x => x.Half);
            f.Single(x => x.Single);
            f.Double(x => x.Double);
        });
        Scalars value = new()
        {
            Bool = true,
            Byte = 200,
            SByte = -3,
            Int16 = -2000,
            UInt16 = 60000,
            Int32 = -5,
            UInt32 = 4_000_000_000,
            Int64 = long.MinValue,
            UInt64 = ulong.MaxValue,
            Int128 = Int128.MinValue + 7,
            UInt128 = UInt128.MaxValue - 7,
            Half = (Half)1.5,
            Single = 3.25f,
            Double = -1e100
        };

        byte[] data = Written(format, value);

        Assert.Equal(value, Read(format, data));
        Assert.Equal(format.FixedSize, data.Length);
        ArrayBufferWriter<byte> expected = new();
        expected.WriteBool(value.Bool);
        expected.WriteByte(value.Byte);
        expected.WriteSByte(value.SByte);
        expected.WriteInt16(value.Int16, endianness: order);
        expected.WriteUInt16(value.UInt16, endianness: order);
        expected.WriteInt32(value.Int32, endianness: order);
        expected.WriteUInt32(value.UInt32, endianness: order);
        expected.WriteInt64(value.Int64, endianness: order);
        expected.WriteUInt64(value.UInt64, endianness: order);
        expected.WriteInt128(value.Int128, endianness: order);
        expected.WriteUInt128(value.UInt128, endianness: order);
        expected.WriteHalf(value.Half, endianness: order);
        expected.WriteSingle(value.Single, endianness: order);
        expected.WriteDouble(value.Double, endianness: order);
        Assert.Equal(expected.WrittenSpan.ToArray(), data);
    }

    /// <summary>Bit fields fill their group from the most or the least significant bit, in small groups and large ones.</summary>
    [Theory]
    [InlineData(BitEndianness.Big, 8)]
    [InlineData(BitEndianness.Little, 8)]
    [InlineData(BitEndianness.Big, 16)]
    [InlineData(BitEndianness.Little, 16)]
    public void Bits_PackAndUnpack(BitEndianness order, int bytes)
    {
        IBinaryFormat<Flags> format = BinaryFormat.Define<Flags>(f => f.Bits(bytes, order, b =>
        {
            b.Flag(x => x.Urgent);
            b.UInt(x => x.Priority, 3);
            b.Enum(x => x.Kind, 2);
            b.Int(x => x.Offset, 11);
            b.Enum(x => x.Trend, 32);
            b.UInt(x => x.Wide, 13);
            if (bytes > 8)
            {
                b.Reserved((bytes * 8) - 62);
            }
            else
            {
                b.Reserved(2);
            }
        }));
        Flags value = new() { Urgent = true, Priority = 6, Kind = ReportKind.Note, Offset = -1000, Trend = Trend.Level, Wide = 8000 };

        if (bytes is 8)
        {
            value.Trend = Trend.Up;
        }

        byte[] data = Written(format, value);
        Flags read = Read(format, data);

        Assert.Equivalent(value, read, strict: true);
        Assert.Equal(bytes, data.Length);
        Span<byte> expected = new byte[bytes];
        int index = 0;
        foreach ((ulong raw, int width) in new (ulong, int)[] { (1, 1), (6, 3), (2, 2), ((ulong)(-1000 & 0x7FF), 11), ((ulong)value.Trend, 32), (8000, 13) })
        {
            for (int bit = 0; bit < width; bit++)
            {
                Bit.Write(expected, index++, (raw >> (order is BitEndianness.Big ? width - 1 - bit : bit) & 1) is 1, order);
            }
        }

        Assert.Equal(expected.ToArray(), data);
    }

    /// <summary>A value too wide for its bits is refused with the field named, and nothing is written.</summary>
    [Fact]
    public void Bits_RefuseWhatDoesNotFit()
    {
        IBinaryFormat<Flags> format = BinaryFormat.Define<Flags>(f =>
        {
            f.Bits(2, BitEndianness.Big, b =>
            {
                b.Flag(x => x.Urgent);
                b.UInt(x => x.Priority, 3);
                b.Enum(x => x.Kind, 2);
                b.Int(x => x.Offset, 4);
                b.Enum(x => x.Trend, 6);
            });
            f.Ignore(x => x.Wide);
        });
        ArrayBufferWriter<byte> writer = new();

        foreach (Flags bad in new Flags[]
        {
            new() { Priority = 8 }, new() { Priority = -1 }, new() { Kind = (ReportKind)4 }, new() { Offset = 8 }, new() { Offset = -9 }, new() { Trend = Trend.Down }
        })
        {
            Assert.Contains("Flags.", Assert.Throws<ArgumentException>(() => format.Write(writer, bad)).Message);
        }

        Assert.Equal(0, writer.WrittenCount);
    }

    /// <summary>A count or a length can come from an earlier field.</summary>
    [Fact]
    public void Sizes_FromAnEarlierField()
    {
        IBinaryFormat<Counted> format = BinaryFormat.Define<Counted>(f =>
        {
            IBinaryField<byte> count = f.Byte(x => x.Count);
            f.List(x => x.Items, BinarySize.From(count), BinaryCodec.UInt16());
            f.Text(x => x.Name, BinarySize.From(count));
        });
        Counted value = new() { Count = 2, Items = [1, 2], Name = "ab" };

        Assert.Equal([2, 0, 1, 0, 2, (byte)'a', (byte)'b'], Written(format, value));
        RoundTrip(format, value);
        RoundTrip(format, new Counted { Count = 0 });
        Assert.Throws<ArgumentException>(() => Written(format, new() { Count = 3, Items = [1, 2], Name = "ab" }));
        Assert.Throws<ArgumentException>(() => Written(format, new() { Count = 1, Items = [1], Name = "ab" }));
        Assert.Throws<InvalidDataException>(() => Read(format, [3, 0, 1]));
    }

    /// <summary>Text can be prefixed, terminated, or take the rest.</summary>
    [Fact]
    public void Text_Sizes()
    {
        IBinaryFormat<Box<string>> prefixed = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, BinarySize.Prefixed<uint>(ByteEndianness.Little)));
        IBinaryFormat<Box<string>> terminated = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, BinarySize.Terminated()));
        IBinaryFormat<Box<string>> rest = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, BinarySize.Rest));
        IBinaryFormat<Box<string>> wide = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, BinarySize.Prefixed<byte>(), encoding: Encoding.Unicode));

        Assert.Equal([2, 0, 0, 0, (byte)'h', (byte)'i'], Written(prefixed, new() { Value = "hi" }));
        Assert.Equal([(byte)'h', (byte)'i', 0], Written(terminated, new() { Value = "hi" }));
        Assert.Equal("hi"u8.ToArray(), Written(rest, new() { Value = "hi" }));
        Assert.Equal([4, (byte)'h', 0, (byte)'i', 0], Written(wide, new() { Value = "hi" }));
        foreach (IBinaryFormat<Box<string>> format in new[] { prefixed, terminated, rest, wide })
        {
            RoundTrip(format, new Box<string> { Value = "héllo " });
            RoundTrip(format, new Box<string> { Value = "" });
        }

        Assert.Throws<ArgumentException>(() => Written(terminated, new() { Value = "a\0b" }));
        Assert.Throws<InvalidDataException>(() => Read(terminated, "hi"u8.ToArray()));
        Assert.Throws<InvalidDataException>(() => Read(prefixed, [9, 0, 0, 0, 1]));
        Assert.Throws<InvalidDataException>(() => Read(rest, [0xFF]));
    }

    /// <summary>Text that would not read back as it is is refused unless the field is lossy.</summary>
    [Fact]
    public void Text_Strict_AndLossy()
    {
        IBinaryFormat<Box<string>> strict = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, 4, encoding: Encoding.ASCII));
        IBinaryFormat<Box<string>> lossy = BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, 4, encoding: Encoding.ASCII, lossy: true));

        foreach (string bad in new[] { "ab ", "é", "abcde" })
        {
            Assert.Throws<ArgumentException>(() => Written(strict, new() { Value = bad }));
        }

        Assert.Equal("ab  "u8.ToArray(), Written(lossy, new() { Value = "ab " }));
        Assert.Equal("?   "u8.ToArray(), Written(lossy, new() { Value = "é" }));
        Assert.Throws<ArgumentException>(() => Written(lossy, new() { Value = "abcde" }));
        Assert.Throws<ArgumentException>(() => Written(strict, new() { Value = null! }));
    }

    /// <summary>A field with an empty character reads it as no value, and text cannot start with it.</summary>
    [Fact]
    public void Empty_IsNoValue()
    {
        IBinaryFormat<Box<string?>> text = BinaryFormat.Define<Box<string?>>(f => f.Text(x => x.Value, 3, empty: '-'));
        IBinaryFormat<Box<DateTime?>> date = BinaryFormat.Define<Box<DateTime?>>(f => f.DateText(x => x.Value, "yyyyMMdd", empty: '-'));
        IBinaryFormat<Box<int>> required = BinaryFormat.Define<Box<int>>(f => f.NumberText(x => x.Value, 3, empty: '-'));

        Assert.Equal("---"u8.ToArray(), Written(text, new() { Value = null }));
        Assert.Null(Read(text, "---"u8.ToArray()).Value);
        Assert.Null(Read(date, "--------"u8.ToArray()).Value);
        Assert.Equal("007"u8.ToArray(), Written(required, new() { Value = 7 }));
        Assert.Throws<ArgumentException>(() => Written(required, new() { Value = -7 }));
        Assert.Throws<ArgumentException>(() => Written(text, new() { Value = "-a" }));
        Assert.Throws<InvalidDataException>(() => Read(required, "---"u8.ToArray()));
    }

    /// <summary>Numbers as text are zero-filled with the sign first, and nothing else is a number.</summary>
    [Fact]
    public void NumberText_Formats()
    {
        IBinaryFormat<Box<int>> fixedSize = BinaryFormat.Define<Box<int>>(f => f.NumberText(x => x.Value, 5));
        IBinaryFormat<Box<int>> terminated = BinaryFormat.Define<Box<int>>(f => f.NumberText(x => x.Value, BinarySize.Terminated((byte)';')));

        Assert.Equal("-0042"u8.ToArray(), Written(fixedSize, new() { Value = -42 }));
        Assert.Equal("00000"u8.ToArray(), Written(fixedSize, new() { Value = 0 }));
        Assert.Equal("-42;"u8.ToArray(), Written(terminated, new() { Value = -42 }));
        Assert.Equal(-42, Read(fixedSize, "-0042"u8.ToArray()).Value);
        RoundTrip(terminated, new Box<int> { Value = int.MinValue });
        Assert.Throws<ArgumentException>(() => Written(fixedSize, new() { Value = 100000 }));
        Assert.Throws<ArgumentException>(() => Written(fixedSize, new() { Value = -10000 }));
        Assert.Throws<InvalidDataException>(() => Read(fixedSize, " 0042"u8.ToArray()));
    }

    /// <summary>A date whose length the format gives is not padded, so a format ending in a space or an encoding of two bytes a character works.</summary>
    [Fact]
    public void DateText_OfTheFormatsLength_IsNotPadded()
    {
        IBinaryFormat<Box<DateTime>> spaced = BinaryFormat.Define<Box<DateTime>>(f => f.DateText(x => x.Value, "yyyyMMdd "));
        IBinaryFormat<Box<DateTime>> wide = BinaryFormat.Define<Box<DateTime>>(f => f.DateText(x => x.Value, "yyyyMMdd", encoding: Encoding.Unicode));
        Box<DateTime> value = new() { Value = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc) };

        Assert.Equal("20260102 "u8.ToArray(), Written(spaced, value));
        RoundTrip(spaced, value);
        Assert.Equal(16, wide.FixedSize);
        RoundTrip(wide, value);
    }

    /// <summary>A date is refused when its format would not give the same date back.</summary>
    [Theory]
    [InlineData("yyyyMMddHHmm", 0, true)]
    [InlineData("yyyyMMddHHmm", 1, false)]
    [InlineData("yyyyMMddHHmmss.fff", 0, true)]
    [InlineData("yyyyMMdd", 0, false)]
    [InlineData("yyMMddHHmm", 0, true)]
    [InlineData("MMddHHmm", 0, true)]
    [InlineData("yyyyMMddhhmm", 0, false)]
    public void DateText_IsStrict(string format, int seconds, bool accepted)
    {
        IBinaryFormat<Box<DateTime>> dates = BinaryFormat.Define<Box<DateTime>>(f => f.DateText(x => x.Value, format));
        Box<DateTime> value = new() { Value = new(DateTime.UtcNow.Year, 1, 2, 15, 4, seconds, DateTimeKind.Utc) };

        if (accepted)
        {
            Assert.Equal(value.Value, Read(dates, Written(dates, value)).Value);
        }
        else
        {
            Assert.Throws<ArgumentException>(() => Written(dates, value));
        }
    }

    /// <summary>A date with no room for its year, or from another century in a two digit year, is refused; a lossy field takes it.</summary>
    [Fact]
    public void DateText_RefusesAnotherYear_UnlessLossy()
    {
        DateTime old = new(1899, 1, 2, 15, 4, 0, DateTimeKind.Utc);
        IBinaryFormat<Box<DateTime>> shortYear = BinaryFormat.Define<Box<DateTime>>(f => f.DateText(x => x.Value, "yyMMddHHmm"));
        IBinaryFormat<Box<DateTime>> lossy = BinaryFormat.Define<Box<DateTime>>(f => f.DateText(x => x.Value, "yyMMddHHmm", lossy: true));

        Assert.Throws<ArgumentException>(() => Written(shortYear, new() { Value = old }));
        Assert.Equal("9901021504"u8.ToArray(), Written(lossy, new() { Value = old }));
        Assert.Throws<ArgumentException>(() => Written(lossy, new() { Value = DateTime.SpecifyKind(old, DateTimeKind.Local) }));
        Assert.Throws<InvalidDataException>(() => Read(shortYear, "9913021504"u8.ToArray()));
    }

    /// <summary>A timestamp between counts is refused unless lossy.</summary>
    [Fact]
    public void Timestamp_IsStrict()
    {
        IBinaryFormat<Box<DateTime>> strict = BinaryFormat.Define<Box<DateTime>>(f => f.Timestamp<ushort>(x => x.Value, Epoch, TimeSpan.FromMinutes(1)));
        IBinaryFormat<Box<DateTime>> lossy = BinaryFormat.Define<Box<DateTime>>(f => f.Timestamp<ushort>(x => x.Value, Epoch, TimeSpan.FromMinutes(1), lossy: true));

        Assert.Equal([0, 2], Written(strict, new() { Value = Epoch.AddMinutes(2) }));
        Assert.Equal([0, 2], Written(lossy, new() { Value = Epoch.AddMinutes(2.5) }));
        Assert.Throws<ArgumentException>(() => Written(strict, new() { Value = Epoch.AddMinutes(2.5) }));
        Assert.Throws<ArgumentException>(() => Written(strict, new() { Value = Epoch.AddMinutes(-1) }));
        Assert.Throws<ArgumentException>(() => Written(strict, new() { Value = Epoch.AddYears(1) }));
    }

    /// <summary>A value on a part that is not written, a part with no value, and a key with no case are all refused.</summary>
    [Fact]
    public void Forks_Refuse()
    {
        Assert.Contains("Note", Assert.Throws<ArgumentException>(() => Written(Reports, Status() with { Note = "x" })).Message);
        Assert.Contains("Report.Code", Assert.Throws<ArgumentException>(() => Written(Reports, Status() with { Code = null })).Message);
        Assert.Throws<ArgumentException>(() => Written(Reports, Status() with { Kind = (ReportKind)9, Code = null }));
        byte[] data = Written(Reports, Status());
        data[5] = 9;
        Assert.Contains("no case", Assert.Throws<InvalidDataException>(() => Read(Reports, data)).Message);
    }

    /// <summary>A default case takes the rest, and a condition can look at any earlier field.</summary>
    [Fact]
    public void Switch_Default_And_When()
    {
        IBinaryFormat<Report> format = BinaryFormat.Define<Report>(f =>
        {
            IBinaryField<int> id = f.Int32(x => x.Id);
            IBinaryField<bool> urgent = f.Bool(x => x.Urgent);
            f.When(urgent, w => w.Byte(x => x.Code));
            f.When(id, value => value > 10, w => w.Text(x => x.Note, 3));
            f.Switch(id, s => s
                .Case(1, c => c.Byte(x => x.Priority))
                .Default(d => d.NumberText(x => x.Number, 2)));
            f.Ignore(x => x.Kind);
            f.Ignore(x => x.Station);
            f.Ignore(x => x.Sent);
            f.Ignore(x => x.Created);
            f.Ignore(x => x.Origin);
            f.Ignore(x => x.Readings);
            f.Ignore(x => x.Comment);
        });

        Assert.Equal([0, 0, 0, 1, 0, 5], Written(format, Status() with { Id = 1, Urgent = false, Code = null, Number = null }));
        Assert.Equal([0, 0, 0, 20, 1, 9, (byte)'a', (byte)'b', (byte)'c', (byte)'4', (byte)'2'], Written(format, Status() with { Id = 20, Note = "abc", Priority = 0 }));
    }

    /// <summary>A value can be one of several types, named by a tag.</summary>
    [Fact]
    public void OneOf_ChoosesByType()
    {
        IBinaryFormat<Circle> circle = BinaryFormat.Define<Circle>(f => f.UInt16(x => x.Radius));
        IBinaryFormat<Label> label = BinaryFormat.Define<Label>(f => f.Text(x => x.Text, BinarySize.Prefixed<byte>()));
        IBinaryFormat<Box<Shape>> shapes = BinaryFormat.Define<Box<Shape>>(f => f.OneOf<Shape, byte>(x => x.Value, o => o.Case(1, circle).Case(2, label)));

        Assert.Equal([1, 0, 7], Written(shapes, new() { Value = new Circle { Radius = 7 } }));
        Assert.Equal([2, 1, (byte)'a'], Written(shapes, new() { Value = new Label { Text = "a" } }));
        Assert.IsType<Label>(Read(shapes, [2, 1, (byte)'a']).Value);
        RoundTrip(shapes, new Box<Shape> { Value = new Circle { Radius = 3 } });
        Assert.Throws<InvalidDataException>(() => Read(shapes, [3, 0]));
        Assert.Throws<ArgumentException>(() => Written(shapes, new()));
    }

    /// <summary>Checksums and section lengths are worked out on write and checked on read.</summary>
    [Fact]
    public void DerivedFields_AreComputedAndChecked()
    {
        IBinaryFormat<Counted> format = BinaryFormat.Define<Counted>(f =>
        {
            f.Section<ushort>(s =>
            {
                s.Byte(x => x.Count);
                s.List(x => x.Items, BinarySize.Rest, BinaryCodec.UInt16());
            });
            f.Text(x => x.Name, BinarySize.Prefixed<byte>());
            f.Checksum<byte>(data =>
            {
                byte sum = 0;
                foreach (byte value in data)
                {
                    sum += value;
                }

                return sum;
            });
        });
        Counted value = new() { Count = 9, Items = [1, 2], Name = "a" };

        byte[] data = Written(format, value);

        Assert.Equal([0, 5, 9, 0, 1, 0, 2, 1, (byte)'a', 115], data);
        RoundTrip(format, value);
        data[^1]++;
        Assert.Contains("checksum", Assert.Throws<InvalidDataException>(() => Read(format, data)).Message);
        Assert.Throws<InvalidDataException>(() => Read(format, [0, 4, 9, 0, 1, 0, 0, 0]));
        Assert.Throws<InvalidDataException>(() => Read(format, [0, 99, 9]));
    }

    /// <summary>Formats nest as values and list items, to a fixed or a stated count, and an error names the way to it.</summary>
    [Fact]
    public void Nesting_AndErrorPaths()
    {
        IBinaryFormat<Box<Position[]>> two = BinaryFormat.Define<Box<Position[]>>(f => f.List(x => x.Value, 2, Positions));
        IBinaryFormat<Box<List<string>>> names = BinaryFormat.Define<Box<List<string>>>(f => f.List(x => x.Value, BinarySize.Prefixed<byte>(), BinaryCodec.Text(3)));
        Box<Position[]> value = new() { Value = [new() { X = 1, Y = 2 }, new() { X = 3, Y = 4 }] };

        Assert.Equal(8, two.FixedSize);
        Assert.Equal(value.Value, Read(two, Written(two, value)).Value);
        Assert.Throws<ArgumentException>(() => Written(two, new() { Value = [] }));
        Assert.Contains("[1]", Assert.Throws<ArgumentException>(() => Written(names, new() { Value = ["a", "abcd"] })).Message);
        Assert.Contains("[1]", Assert.Throws<InvalidDataException>(() => Read(names, [2, 1, 2, 3, 4])).Message);
        Assert.Contains("Report.Station at byte 7", Assert.Throws<InvalidDataException>(() => Read(Reports, Written(Reports, Status())[..9])).Message);
        Assert.Contains("Report.Id", Assert.Throws<InvalidDataException>(() => Read(Reports, [0x7E, 0])).Message);
    }

    /// <summary>A failed read or skip leaves the span where it was.</summary>
    [Fact]
    public void Failures_LeaveTheSpan()
    {
        byte[] data = Written(Reports, Status())[..^1];
        ReadOnlySpan<byte> span = data;

        try
        {
            Reports.Read(ref span);
            Assert.Fail("The read should fail.");
        }
        catch (InvalidDataException)
        {
        }

        try
        {
            Reports.Skip(ref span);
            Assert.Fail("The skip should fail.");
        }
        catch (InvalidDataException)
        {
        }

        Assert.Equal(data.Length, span.Length);
    }

    /// <summary>The description gives offsets and sizes until they depend on the data.</summary>
    [Fact]
    public void Describe_GivesTheLayout()
    {
        string text = Reports.Describe();

        Assert.Contains("     1      4  Report.Id  int32", text);
        Assert.Contains("bits 1+3", text);
        Assert.Contains("    *      1    Report.Code  byte", text);
        Assert.Contains("case Note", text);
    }

    /// <summary>One format is used from many threads at once.</summary>
    [Fact]
    public async Task Format_IsThreadSafe()
        => await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Task.Run(() =>
        {
            for (int count = 0; count < 200; count++)
            {
                Report value = Status() with { Id = (index * 1000) + count };
                Assert.Equal(value.Id, Read(Reports, Written(Reports, value)).Id);
            }
        })));
}
