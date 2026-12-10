# Binary formats

A binary format is the layout of a type, stated once with `BinaryFormat.Define<T>` and used to write, read and skip it, so the three cannot disagree. It suits layouts fixed by an outside specification as much as a host's own. A `FrameSerializer` can use one; the bytes on the wire are only what the format states.

```csharp
IBinaryFormat<Report> format = BinaryFormat.Define<Report>(f =>
{
    f.Int32(x => x.Id);
    IBinaryField<ReportKind> kind = default!;
    f.Bits(2, BitEndianness.Big, b =>
    {
        b.Flag(x => x.Urgent);
        b.UInt(x => x.Priority, 3);
        kind = b.Enum(x => x.Kind, 4);
        b.Reserved(8);
    });
    f.Text(x => x.Station, 8);
    f.Switch(kind, s => s
        .Case(ReportKind.Status, c => c.Byte(x => x.Code))
        .Case(ReportKind.Note, c => c.Text(x => x.Note, BinarySize.Prefixed<ushort>())));
});

format.Write(writer, report);
Report read = format.Read(ref span);
format.Skip(ref span, 3);
```

## The layout

- **Order and defaults:** fields are laid out in the order stated. Text is UTF-8 and numbers big-endian unless `Defaults` or the field says otherwise.
- **Sizes:** text and lists take a `BinarySize`: fixed (a plain number), prefixed by a count, terminated by a byte (text only), the value of an earlier integer field, or the rest of the data (only last). A date with no size takes the length its format gives, which must not vary.
- **Bit fields:** a group is a whole number of bytes, filled from the most or the least significant bit, matching `Bit`; unused bits are reserved. Groups of up to 8 bytes are read as one number, larger ones a byte at a time.
- **Dependencies:** `Switch`, `When` and `BinarySize.From` take the handle a field returned, not a look at the object, so only a field already read and certain to be there can be depended on.
- **Derived values:** `Section` writes the length of a part and checks it on read; `Checksum` covers every byte of the format before it; prefixed counts are computed. None needs a property.
- **Nesting:** a format is itself an `IBinaryCodec<T>`, so it can be a value, a list item or a `OneOf` case of another. A host's own codec covers anything else.

## Consistency

A definition is refused (`InvalidOperationException`, or `ArgumentException` for a bad argument) unless every public settable property is mapped once or ignored, a nullable property has an `empty` character or sits in a condition, nothing follows a part that takes the rest, bit groups are filled exactly and dependencies are sound. A reference property typed by a type parameter cannot be told apart as nullable and is taken not to be.

A write is refused (`ArgumentException`, naming the field) when the value would read back differently: text too long, ending in the pad, starting with the empty character, containing its terminator or not representable in the encoding; a number or enum too wide for its field; a date or timestamp that loses precision, including a year the format drops; a nullable property set on a part that is not written. `lossy: true` on a text, date or timestamp field permits the loss, though never an overflow.

A write is all or nothing. A failed read or skip throws `InvalidDataException`, naming the field and byte, and leaves the span where it was. A skip does not decode or check what it passes over.

## Reading into objects

`T` is a class with a public parameterless constructor. The read creates it and sets each mapped property, `required init` ones included; the compiler's `required` check does not apply, which is why every property must be mapped or deliberately ignored. Positional records and structs are not supported. Properties are accessed through delegates made once, so the engine's use of reflection happens only in `Define`; this needs a runtime that can generate code, so it does not suit ahead-of-time compiled or trimmed hosts.

## Speed

`Define` compiles the layout into a tree of parts: neighbouring fixed-size fields share one bounds check and sit at known offsets, and a skip reads only the counts, lengths and keys that decide how far to go (a fixed layout is skipped with one step, however many are skipped). A write measures and checks the value first, then asks the writer for one span; it allocates nothing, and a read allocates only what it returns. Fields are dispatched through virtual calls and delegates rather than generated code, so a layout of plain numbers costs more than hand-written extension calls (roughly twice), while text and dates dominate and bring the two close.
