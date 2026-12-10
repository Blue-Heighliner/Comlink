namespace BlueHeighliner.Comlink.Tests.Unit.Public.Serialization.Binary;

/// <summary>Definitions that could not be written and read consistently are refused when made.</summary>
public sealed class BinaryDefinitionTests
{
    private static void Refused<T>(Action<IBinaryFormatBuilder<T>> define, string? because = null)
        where T : class
    {
        Exception exception = Assert.ThrowsAny<Exception>(() => BinaryFormat.Define(define));
        Assert.True(exception is InvalidOperationException or ArgumentException, exception.ToString());
        Assert.Contains(because ?? "", exception.Message);
    }

    /// <summary>Each property is mapped once or ignored.</summary>
    [Fact]
    public void Properties_AreAccountedForOnce()
    {
        Refused<Position>(f => f.Int16(x => x.X), "Y");
        Refused<Position>(f => { f.Int16(x => x.X); f.Int16(x => x.X); f.Int16(x => x.Y); }, "twice");
        Refused<Position>(f => { f.Int16(x => x.X); f.Ignore(x => x.X); f.Int16(x => x.Y); });
        Refused<Position>(f => { f.Ignore(x => x.X); f.Int16(x => x.X); f.Int16(x => x.Y); });
        Refused<Position>(f => f.Int32(x => x.X), "does not lay out");
        Refused<Position>(f => f.Int16(x => (short)(x.X + 1)), "select");
        Refused<Box<Shape>>(_ => { });
        Refused<Shape>(_ => { }, "constructor");
    }

    /// <summary>A nullable property needs a way to be absent.</summary>
    [Fact]
    public void Nullable_NeedsAWayToBeAbsent()
    {
        Refused<Box<int?>>(f => f.Int32(x => x.Value), "can be null");
        Refused<Report>(f => f.Text(x => x.Note, 3), "can be null");
        BinaryFormat.Define<Box<string>>(f => f.Text(x => x.Value, 3));
        Refused<Box<int?>>(f => f.NumberText(x => x.Value, 3), "can be null");
    }

    /// <summary>Only a field certain to have been read can be depended on.</summary>
    [Fact]
    public void Dependencies_MustBeEarlierAndCertain()
    {
        IBinaryField<byte> foreign = default!;
        BinaryFormat.Define<Counted>(f =>
        {
            foreign = f.Byte(x => x.Count);
            f.Ignore(x => x.Items);
            f.Ignore(x => x.Name);
        });
        Refused<Counted>(f => { f.Text(x => x.Name, BinarySize.From(foreign)); f.Byte(x => x.Count); f.Ignore(x => x.Items); }, "depended on");
        Refused<Report>(f =>
        {
            IBinaryField<bool> urgent = f.Bool(x => x.Urgent);
            IBinaryField<byte> code = default!;
            f.When(urgent, w => code = w.Byte(x => x.Code));
            f.When(code, value => value > 0, _ => { });
        }, "depended on");
        Refused<Box<float>>(f => f.When(f.Single(x => x.Value), value => value > 0, _ => { }), "depended on");
    }

    /// <summary>Nothing follows what takes the rest, and a list item must say where it ends.</summary>
    [Fact]
    public void OpenEnded_MustComeLast()
    {
        Refused<Counted>(f => { f.Text(x => x.Name, BinarySize.Rest); f.Byte(x => x.Count); f.Ignore(x => x.Items); }, "nothing can follow");
        Refused<Box<List<string>>>(f => f.List(x => x.Value, 2, BinaryCodec.Text(BinarySize.Rest)), "where it ends");
    }

    /// <summary>Sizes, characters, formats, bit widths and tags that cannot work are refused.</summary>
    [Fact]
    public void Layouts_ThatCannotWork_AreRefused()
    {
        Refused<Box<string>>(f => f.Text(x => x.Value, 4, empty: ' '), "differ");
        Refused<Box<string>>(f => f.Text(x => x.Value, BinarySize.Rest, empty: '-'), "fixed size");
        Refused<Box<string>>(f => f.Text(x => x.Value, 4, 'é'), "one byte");
        Refused<Box<string>>(f => f.Text(x => x.Value, 4, encoding: Encoding.Unicode), "one byte");
        Refused<Box<string>>(f => f.Text(x => x.Value, BinarySize.Terminated(), encoding: Encoding.Unicode));
        Refused<Box<DateTime>>(f => f.DateText(x => x.Value, "M/d"), "varies");
        Refused<Box<DateTime>>(f => f.Timestamp<int>(x => x.Value, new DateTime(2000, 1, 1)), "UTC");
        Refused<Box<List<int>>>(f => f.List(x => x.Value, BinarySize.Terminated(), BinaryCodec.Int32()), "ended by a byte");
        Refused<Flags>(f => f.Bits(1, BitEndianness.Big, b => b.Flag(x => x.Urgent)), "reserve");
        Refused<Flags>(f => f.Bits(1, BitEndianness.Big, b => b.UInt(x => x.Priority, 32)), "bits");
        Refused<Flags>(f => f.Bits(1, BitEndianness.Big, b => b.Int(x => x.Wide, 3)), "signed");
        Refused<Box<Shape>>(f => f.OneOf<Shape, byte>(x => x.Value, _ => { }), "at least one");
        Assert.Throws<ArgumentException>(() => BinaryCodec.Text(BinarySize.From<int>(null!)));
        Assert.Throws<ArgumentException>(() => BinarySize.Prefixed<ulong>());
        Assert.Throws<ArgumentOutOfRangeException>(() => BinarySize.Fixed(0));
    }

    /// <summary>A switch states each key once and has one default.</summary>
    [Fact]
    public void Switch_StatesEachKeyOnce()
    {
        Refused<Box<int>>(f => f.Switch(f.Int32(x => x.Value), s => s.Case(1, _ => { }).Case(1, _ => { })), "two cases");
        Refused<Box<int>>(f => f.Switch(f.Int32(x => x.Value), s =>
        {
            s.Default(_ => { });
            s.Default(_ => { });
        }), "one default");
    }
}
