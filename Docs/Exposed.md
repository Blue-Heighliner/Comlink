# Exposed for external code

What the package deliberately makes public so that a host's own code can use it, beyond configuring and starting the engine: services to ask for, utilities to use directly, and the mocks for testing custom handlers. This is the one file that lists types: it is kept current whenever something is added to, or removed from, what is exposed, and the tests guard that nothing else becomes public by accident.

## Services

Asked for through dependency injection, in a constructor or in a `required` property, by a handler or by any class built from the container. Each is registered by the engine; a host that registers its own implementation for the interface takes precedence.

- `IUserCatalog<TLevel, TProfile>` - who is on the network, each as a `UserInfo<TLevel, TProfile>`: the current user, every user the network configuration lists, the ones reachable right now, and the groups (`GroupInfo`) with their members expanded. Reads the current state each time, so it follows refreshes and connections. Only in the running engine.
- `INetwork<TFrame, TPriority, TLevel, TAspect>` - what a frame handler acts with: send a frame to a directly connected user, record a received message, set delivery statuses and the network indicator, send to interfaces and external systems, keep and find stored messages, expand destinations, read auto forward targets. Typed by what the host stated in `Types`. Only in the running engine.
- `IServiceConnection<TPriority, TLevel, TAspect, TProfile>` - the host's high-level handle on the running engine: send a message, observe received messages and delivery status, mark a message read, list users. Only in the running engine.
- `ILogger` - writes to the engine's log under a category and a required event identifier (`CL` is the engine's prefix, so a host uses its own), with or without an exception, for components that are not the engine. In the configuration's container too, where it writes nothing.
- `IDebugMode` - whether the application was compiled with its own `DEBUG` constant (recorded in its assembly by the package's build targets). In the configuration's container too, so a configuration can state settings from it, such as `StackTrace(debug.IsDebug)`.
- `IDataStore` - keeps the host's own records between runs: `Save(id, record)` writes a record of any class, typically a record type, as JSON under an identifier (replacing what was there) and `Load<T>(id)` reads it back or returns `null`. One file per identifier in the app's data folder. Only in the running engine.
- `IDataPool` - rents byte buffers from a pool, as an `IMemoryOwner<byte>` of exactly the size asked for that returns the buffer when disposed. A rented buffer is always zeroed, since every buffer is wiped as it goes back; `Rent(size)` gives an empty one and `RentCopy(span)` one filled with a copy of the span. In the configuration's container too.

## Utilities

Plain types, used directly.

- `Bit` with `BitEndianness` - `Bit.Read` and `Bit.Write` read and write one bit of a span of bytes by index across the whole span (an index may be greater than 7), numbering the bits of each byte from its least significant end (`Little`) or its most significant end (`Big`).
- `BiDictionary<TLeft, TRight>` - pairs that can be looked up from either side, where each value is in exactly one pair; `ToBiDictionary` builds one from a dictionary, any sequence of pairs, or a sequence and two selectors.
- `BufferWriterExtensions` and `SpanReaderExtensions` - write fixed-layout data into any `IBufferWriter<byte>` and read it back from a `ReadOnlySpan<byte>`. Text, decimal numbers and UTC dates as text: `WriteText`, `WriteNumberText`, `WriteDateText` (dates take the format string the caller gives, and an optional trailing `Z`), read back by `ReadText`, `ReadNumberText`, `ReadDateText` (dates in UTC). Every write takes an optional `repeat` (once unless stated, zero writes nothing), which also writes a byte any number of times. Each text write is as it is, or with a `length` in bytes as a fixed-width field filled at the end with a `pad` character; with an `empty` character a null value fills the whole field and the read, given the same `empty`, returns null. `ReadDateText` takes the `empty` right after the format, and without a `length` takes as many bytes as the format gives, which needs a format whose text is always the same length. Booleans are one byte, 1 or 0 (`WriteBool`, `ReadBool`). The optional `encoding` is UTF-8 when not given, and `pad` and `empty` must be one byte in it. Numbers of every primitive type in a `ByteEndianness` (`Little` or `Big`, whatever the machine itself uses; `Big`, the order of network protocols, when not stated): `WriteByte`, `WriteSByte`, `WriteInt16`, `WriteUInt16`, `WriteInt32`, `WriteUInt32`, `WriteInt64`, `WriteUInt64`, `WriteInt128`, `WriteUInt128`, `WriteHalf`, `WriteSingle` and `WriteDouble` (floating-point as their IEEE 754 bits; a byte has no order), each with a `Read` counterpart. The span is the read position: a read takes from its front and moves it on, so the same span variable is passed from one read to the next. Data that is not needed is passed over without decoding or checking it: `Advance(count)` skips bytes, and every read has a `Skip` counterpart (`SkipInt32`, `SkipText` and so on) with an optional `repeat`; a skip past the end moves nothing. A write encodes the value once on the stack (a pooled buffer for a text field too long for it) and copies it into the writer for each repeat; a read that runs past the end or finds a malformed field throws `InvalidDataException`.
- `BinaryFormat` - `Define<T>` states the binary layout of a type once, field by field, and gives an `IBinaryFormat<T>` that writes, reads and skips it: numbers, booleans, enums, bit fields, text, dates, timestamps, nested formats, lists (sized by `BinarySize`, depending on earlier fields through `IBinaryField<T>`), parts chosen by an earlier field or by type, lengths and checksums, with definition-time and write-time checks that what is written reads back.
- `IBinaryCodec<TValue>` and `BinaryCodec` - the layout of one value, for list items and nested values of a format; a host implements `IBinaryCodec<TValue>` for a layout the builder cannot state.
- `StringExtensions` - `AddSpacesToPascalCase()` puts a space between the words of Pascal or camel case text (`HTTPServer` becomes `HTTP Server`), such as to turn an enum member name into a label.
- `NullExtensions` - `NotNull(message)` returns a value that may be null or throws `InvalidOperationException` when it is, for use where a non-null value is needed.
- `TimestampExtensions` - `ToTimestamp<T>(epoch, unit)` on a UTC `DateTime` and `FromTimestamp(epoch, unit)` on any integer convert between dates and timestamps, whole units (a second unless `unit` says otherwise) since an epoch the caller states, such as 1970 for Unix time. `T` is the integer type of the timestamp, a date rounds down to a whole unit, and a timestamp that does not fit throws `OverflowException`.
- `ISeekableBufferWriter<T>` - an `IBufferWriter<T>` with `Length` and a settable `Position`, so bytes already written can be overwritten, such as a length prefix known only after the body.
- `MemoryOwner<T>` - an `IMemoryOwner<T>` over memory someone else owns: it hands the memory out and disposing it does nothing.
- `IPredictiveBufferWriter<T>` - an `IBufferWriter<T>` with `Predict(size)`, to say how many more items will be written so the buffer is allocated once: a later prediction replaces the earlier one rather than adding to it, and a prediction only ever enlarges the buffer, never shrinks it.
- `PooledBufferWriter<T>` - an `ISeekableBufferWriter<T>` and `IPredictiveBufferWriter<T>` over a pooled array (`PooledBufferWriter<byte>` for a serializer to write into).
- `IUserInfo`, `UserInfo<TLevel, TProfile>` and `NoProfile` - everything known about a user, as the engine hands it to a host: always the `UserInfo<TLevel, TProfile>` typed by the profile record the host stated in its `Types` call (`NoProfile` for none), which implements the non-generic `IUserInfo` for code that does not care about the profile.
- `LogCategories` - the categories the engine logs under and which of them are written by default, for use with `ILogger`.

## Test fakes

The `BlueHeighliner.Comlink` package also has, in the `BlueHeighliner.Comlink.Testing` namespace, a fake of every context the engine hands to a host's handlers and of every service above, so custom handlers and components can be unit tested without the engine and without any mocking library. Each is a plain class implementing the interface, so a test hands the fake itself to the code under test. A fake gets what it answers from its constructor and settable properties, accepts what the code does with it, and records that in lists a test asserts on.

- `FakeDeleteContext` for `IDeleteContext`, handed to `IDeleteHandler.CanDelete`.
- `FakeFramePacketCreateContext<TFrame>` for `IFramePacketCreateContext<TFrame>`, handed to `IPacketHandler.CreateFramePacket`.
- `FakeDraftBlockContext<,,>` for `IDraftBlockContext<,,>`, handed to `IDraftHandler.IsBlocked`, and `FakeDraftContext<,,>` for `IDraftContext<,,>`, handed to `IsAlert` and `GetHeader`.
- `FakeNetworkConnectedContext`, `FakeNetworkDisconnectedContext`, `FakeNetworkReceivedContext<TFrame>`, `FakeNetworkSentContext<,,>`, `FakeNetworkReadContext<,,>` and `FakeNetworkRetrievalContext`, for the contexts of the six methods of `IFrameHandler`.
- `FakeFrameHandshakeContext<TFrame>` and `FakePacketHandshakeContext<TPacket>`, for the handshake contexts: what a handler sends is recorded in `Sent` and accepted (`SendResult`), `Accept` (`Accepted`) and `Reject` (`Rejected`, with the reasons) are recorded and finish at once.
- `EngineConfigurationTesting.Verify<TConfiguration>(configureServices)` - checks a host's `IEngineConfiguration` in a unit test without starting an engine: it runs against the real builder with the checks of `Engine.Start`, and builds every component the configuration states (handlers, serializers, formats, heartbeat and handshake handlers, the configuration handler) through dependency injection, so an incomplete configuration or a missing constructor argument throws `InvalidOperationException`. The services the engine supplies (`INetwork`, `IUserCatalog`, `IServiceConnection`, `IDataStore`) are the fakes below, and the host's own `configureServices` registrations apply as in the running engine.
- `FakeIpConnectionInfo` and `FakeSerialConnectionInfo`, for `IIpConnectionInfo` and `ISerialConnectionInfo`: the connection a fake handshake context describes, with every property settable (a serial one is never inbound, as in the engine), so a handler that branches on the kind of connection can be tested with either.
- `FakeImportFormatContext<,>` for `IImportFormatContext<,>`, handed to a custom import format's reader: every addition is recorded in `Messages`, `Drafts`, `Notes` and `StagedSends`.

Services:

- `FakeUserCatalog<TLevel, TProfile>` for `IUserCatalog<TLevel, TProfile>`: the users, groups and connections it is given, settable afterwards.
- `FakeNetwork<,,,>` for `INetwork<,,,>`: every send is accepted (`SendResult`) and every other operation finishes at once, each recorded in a list of its own (`Sent`, `SentToInterfaces`, `SentStatuses` and so on); `FoundMessages` and `AutoForwardTargets` set what it finds, and `GetDestinations` answers the distinct targets with no one left out.
- `FakeServiceConnection<,,,>` for `IServiceConnection<,,,>`: connects at once, answers `CurrentUser`, `Users` and `ConnectedUsers`, accepts and records sends and mark read, and raises the engine's events with `RaiseMessageReceived` and `RaiseDeliveryStatusChanged`.
- `FakeLogger` for `ILogger`: records every entry as a `FakeLogEntry` in `Entries`, and refuses an entry with no identifier as the engine's does.
- `FakeDebugMode` for `IDebugMode` and `FakeDataPool` for `IDataPool`: the former says what it is told, the latter rents a new array of the size asked, or a copy of the span given, each time.
- `FakeDataStore` for `IDataStore`: keeps the saved instances in memory in `Items`, by identifier whatever the case, so a test can set up what a component finds and read what it saved.

```csharp
FakeNetworkReceivedContext<MyFrame> context = new(new MyFrame { Body = "hi" }, "ALICE");
FakeNetwork<MyFrame, MyPriority, MyLevel, MyAspect> network = new();
MyFrameHandler handler = new(new FakeUserCatalog<MyLevel, NoProfile>(new UserInfo<MyLevel, NoProfile> { Name = "ME" }), network);

await handler.OnReceived(context);

Assert.Single(network.Sent);
```
