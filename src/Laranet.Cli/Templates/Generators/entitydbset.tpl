using {{EntityNamespace}};
using Microsoft.EntityFrameworkCore;

namespace {{Namespace}};

/// <summary>
/// One file per DbSet keeps the context from becoming the file everyone edits.
/// </summary>
public sealed partial class AppDbContext
{
    public DbSet<{{Name}}> {{Plural}} => Set<{{Name}}>();
}
