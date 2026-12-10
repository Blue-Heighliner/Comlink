namespace BlueHeighliner.Comlink;

/// <summary>The ways a <see cref="BinarySize"/> says how long something is.</summary>
internal enum BinarySizeKind
{
    /// <summary>Always the same.</summary>
    Fixed,

    /// <summary>Written in front.</summary>
    Prefixed,

    /// <summary>Ended by a byte.</summary>
    Terminated,

    /// <summary>Whatever is left.</summary>
    Rest,

    /// <summary>The value of an earlier field.</summary>
    Field
}
