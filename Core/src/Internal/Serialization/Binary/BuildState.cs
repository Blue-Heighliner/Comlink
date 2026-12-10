namespace BlueHeighliner.Comlink;

/// <summary>What every part of one definition shares.</summary>
internal sealed class BuildState
{
    /// <summary>How many fields something depends on.</summary>
    public int KeyCount { get; set; }

    /// <summary>The properties deliberately left out.</summary>
    public HashSet<string> Ignored { get; } = [];
}
