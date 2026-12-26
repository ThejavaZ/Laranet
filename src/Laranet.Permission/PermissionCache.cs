namespace Laranet.Permission;

/// <summary>
/// Singleton in-process epoch used to invalidate cached effective permissions when
/// assignments change. Multi-node invalidation is not provided in this version.
/// </summary>
public sealed class PermissionCache
{
    private long version;

    /// <summary>Gets the current cache version.</summary>
    public long Version => Interlocked.Read(ref version);

    /// <summary>
    /// Increments the version so all previously cached effective permission sets become stale.
    /// </summary>
    public void Invalidate() => Interlocked.Increment(ref version);
}
