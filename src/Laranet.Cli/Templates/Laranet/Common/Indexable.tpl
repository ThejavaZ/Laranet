namespace {{RootNamespace}}.Common;

/// <summary>
/// Contract for a type that can be listed, searched, and paged.
/// </summary>
/// <remarks>STUB — apply it to the entities that share the list behaviour.</remarks>
public interface Indexable
{
    /// <summary>The text matched against the search term.</summary>
    string? ToSearchText();
}
