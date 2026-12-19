namespace {{RootNamespace}}.Common;

/// <summary>
/// Base shape for returned view models.
/// </summary>
/// <remarks>STUB — replace with the fields every response shares.</remarks>
public abstract class BaseViewModel
{
    /// <summary>The public identifier, never the database key.</summary>
    public Guid Uuid { get; set; }

    /// <summary>Whether the record is active.</summary>
    public bool Status { get; set; } = true;
}
