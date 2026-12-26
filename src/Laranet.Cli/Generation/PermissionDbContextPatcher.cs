using System.Text.RegularExpressions;

namespace Laranet.Cli.Generation;

/// <summary>
/// Applies the minimal, idempotent edits needed for an existing Identity DbContext to
/// implement <c>IPermissionDbContext</c> without rewriting the developer's code.
/// </summary>
internal static partial class PermissionDbContextPatcher
{
    private const string InterfaceUsing = "using Laranet.Permission;";
    private const string EntitiesUsing = "using Laranet.Permission.Entities;";

    public static string? FindContextFile(string projectDirectory, string contextName)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };

        var directory = new DirectoryInfo(projectDirectory);
        var declaration = new Regex($@"\bclass\s+{Regex.Escape(contextName)}\b");

        foreach (var file in directory.EnumerateFiles("*.cs", options))
        {
            var relative = Path.GetRelativePath(projectDirectory, file.FullName);

            if (relative.Split(Path.DirectorySeparatorChar)
                .Any(segment => segment is "bin" or "obj"))
            {
                continue;
            }

            var content = File.ReadAllText(file.FullName);

            if (declaration.IsMatch(content) &&
                content.Contains("IdentityDbContext", StringComparison.Ordinal))
            {
                return file.FullName;
            }
        }

        return null;
    }

    /// <summary>
    /// Patches the DbContext file in place unless <paramref name="dryRun"/> is set.
    /// </summary>
    /// <returns>The human-readable list of changes applied or previewed.</returns>
    public static IReadOnlyList<string> Patch(string filePath, bool dryRun)
    {
        var original = File.ReadAllText(filePath);
        var content = original;
        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var changes = new List<string>();

        if (!content.Contains(InterfaceUsing, StringComparison.Ordinal))
        {
            content = InsertUsing(content, InterfaceUsing, eol);
            changes.Add("using Laranet.Permission;");
        }

        if (!content.Contains(EntitiesUsing, StringComparison.Ordinal))
        {
            content = InsertUsing(content, EntitiesUsing, eol);
            changes.Add("using Laranet.Permission.Entities;");
        }

        if (!content.Contains("IPermissionDbContext", StringComparison.Ordinal))
        {
            var patched = AddInterface(content);

            if (patched is not null)
            {
                content = patched;
                changes.Add("IPermissionDbContext on the DbContext declaration");
            }
        }

        if (!content.Contains("Set<RolePermission>()", StringComparison.Ordinal))
        {
            var dbSets = string.Join(eol,
            [
                "    public DbSet<Laranet.Permission.Entities.Permission> Permissions => Set<Laranet.Permission.Entities.Permission>();",
                "    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();",
                "    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();",
            ]);
            var patched = InsertDbSets(content, dbSets, eol);

            if (patched is not null)
            {
                content = patched;
                changes.Add("Permissions, RolePermissions, and UserPermissions DbSets");
            }
        }

        if (!content.Contains("modelBuilder.ApplyLaranetPermissions()", StringComparison.Ordinal))
        {
            var patched = AddModelConfiguration(content, eol);

            if (patched is not null)
            {
                content = patched;
                changes.Add("modelBuilder.ApplyLaranetPermissions()");
            }
        }

        if (!dryRun && !string.Equals(original, content, StringComparison.Ordinal))
        {
            File.WriteAllText(filePath, content);
        }

        return changes;
    }

    private static string InsertUsing(string content, string directive, string eol)
    {
        var lines = content.Split(eol);
        var lastUsing = -1;

        for (var index = 0; index < lines.Length; index++)
        {
            if (lines[index].StartsWith("using ", StringComparison.Ordinal) &&
                lines[index].TrimEnd().EndsWith(';'))
            {
                lastUsing = index;
            }
        }

        if (lastUsing < 0)
        {
            return directive + eol + content;
        }

        var updated = new List<string>(lines);
        updated.Insert(lastUsing + 1, directive);

        return string.Join(eol, updated);
    }

    private static string? AddInterface(string content)
    {
        var classMatch = ClassDeclarationRegex().Match(content);

        if (!classMatch.Success)
        {
            return null;
        }

        var classIndex = classMatch.Index;
        var openBrace = content.IndexOf('{', classIndex);

        if (openBrace < 0)
        {
            return null;
        }

        var declaration = content[classIndex..openBrace];
        var baseIndex = declaration.IndexOf("IdentityDbContext<", StringComparison.Ordinal);
        var isGenericIdentity = baseIndex >= 0;

        if (!isGenericIdentity)
        {
            baseIndex = declaration.IndexOf("DbContext", StringComparison.Ordinal);
        }

        if (baseIndex < 0)
        {
            return null;
        }

        var insertion = isGenericIdentity
            ? declaration.IndexOf('>', baseIndex) + 1
            : baseIndex + "DbContext".Length;

        if (insertion > declaration.Length)
        {
            return null;
        }

        if (declaration[insertion] == '(')
        {
            var close = declaration.IndexOf(')', insertion);

            if (close > insertion)
            {
                insertion = close + 1;
            }
        }

        var absolute = classIndex + insertion;

        return content[..absolute] + ", IPermissionDbContext" + content[absolute..];
    }

    private static string? InsertDbSets(string content, string dbSets, string eol)
    {
        var classMatch = ClassDeclarationRegex().Match(content);

        if (!classMatch.Success)
        {
            return null;
        }

        var openBrace = content.IndexOf('{', classMatch.Index);

        if (openBrace < 0)
        {
            return null;
        }

        var insertion = openBrace + 1;
        var lineStart = content.LastIndexOf('\n', insertion - 1) + 1;
        var alreadyOnNewLine = string.IsNullOrWhiteSpace(
            content[lineStart..insertion]);

        var prefix = alreadyOnNewLine ? string.Empty : eol;
        var block = prefix + dbSets + eol;

        return content[..insertion] + block + content[insertion..];
    }

    private static string? AddModelConfiguration(string content, string eol)
    {
        const string call = "base.OnModelCreating(modelBuilder);";
        var index = content.IndexOf(call, StringComparison.Ordinal);

        if (index < 0)
        {
            return null;
        }

        var lineStart = content.LastIndexOf('\n', index) + 1;
        var indent = content[lineStart..index];
        var insertion = index + call.Length;

        return content[..insertion] +
            eol + indent + "modelBuilder.ApplyLaranetPermissions();" +
            content[insertion..];
    }

    [GeneratedRegex(@"\bclass\s+[A-Za-z_][A-Za-z0-9_]*\b[^{;]*", RegexOptions.Singleline)]
    private static partial Regex ClassDeclarationRegex();
}
