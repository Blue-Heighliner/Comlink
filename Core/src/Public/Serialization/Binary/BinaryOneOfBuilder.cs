namespace BlueHeighliner.Comlink;

/// <summary>States the types a value can be and the tag that names each.</summary>
/// <typeparam name="TBase">The declared type of the value.</typeparam>
/// <typeparam name="TTag">The integer the tag is written as.</typeparam>
public interface IBinaryOneOfBuilder<TBase, TTag>
    where TBase : class
{
    /// <summary>A type the value can be, matched exactly.</summary>
    /// <param name="tag">The tag written in front of it.</param>
    /// <param name="codec">Its layout.</param>
    IBinaryOneOfBuilder<TBase, TTag> Case<TDerived>(TTag tag, IBinaryCodec<TDerived> codec)
        where TDerived : TBase;
}
