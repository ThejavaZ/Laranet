using System.Text.RegularExpressions;

namespace Laranet.Cli.Generation;

/// <summary>
/// Applies the minimal, idempotent edits needed for an existing EF Core
/// <c>DbContext</c> to implement <c>ITenantDbContext</c> and apply tenant filters.
/// </summary>
internal static partial class MultiTenancyDbContextPatcher
{
    private const string MultiTenancyUsing = "using Laranet.MultiTenancy;";
    private const string EntitiesUsing = "using Laranet.MultiTenancy.Entities;";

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
                content.Contains("DbContext", StringComparison.Ordinal))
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
    public static IReadOnlyList<string> Patch(string filePath, string contextName, bool dryRun)
    {
        var original = File.ReadAllText(filePath);
        var content = original;
        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var changes = new List<string>();

        if (!content.Contains(MultiTenancyUsing, StringComparison.Ordinal))
        {
            content = InsertUsing(content, MultiTenancyUsing, eol);
            changes.Add(MultiTenancyUsing);
        }

        if (!content.Contains(EntitiesUsing, StringComparison.Ordinal))
        {
            content = InsertUsing(content, EntitiesUsing, eol);
            changes.Add(EntitiesUsing);
        }

        if (!content.Contains("ITenantDbContext", StringComparison.Ordinal))
        {
            var patched = AddInterface(content, contextName);

            if (patched is not null)
            {
                content = patched;
                changes.Add("ITenantDbContext on the DbContext declaration");
            }
        }

        if (!content.Contains("ITenantContextAccessor", StringComparison.Ordinal))
        {
            var patched = AddAccessorConstructor(content, contextName, eol);

            if (patched is not null)
            {
                content = patched;
                changes.Add("optional ITenantContextAccessor constructor parameter");
            }
        }

        if (!content.Contains("DbSet<Tenant> Tenants", StringComparison.Ordinal))
        {
            var patched = InsertDbSet(content, contextName, eol);

            if (patched is not null)
            {
                content = patched;
                changes.Add("Tenants DbSet");
            }
        }

        if (!content.Contains("modelBuilder.ApplyLaranetMultiTenancy", StringComparison.Ordinal))
        {
            var patched = AddModelConfiguration(content, eol);

            if (patched is not null)
            {
                content = patched;
                changes.Add("modelBuilder.ApplyLaranetMultiTenancy(_tenantContextAccessor)");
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

    private static string? AddInterface(string content, string contextName)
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

        return content[..(classIndex + insertion)] +
            ", ITenantDbContext" +
            content[(classIndex + insertion)..];
    }

    private static string? AddAccessorConstructor(
        string content,
        string contextName,
        string eol)
    {
        var signature = $"public {contextName}(DbContextOptions<{contextName}> options)";

        if (!content.Contains(signature, StringComparison.Ordinal))
        {
            return null;
        }

        var index = content.IndexOf(signature, StringComparison.Ordinal);
        var close = content.IndexOf(')', index);

        if (close < 0)
        {
            return null;
        }

        var updated = content[..close] +
            ", ITenantContextAccessor? tenantContextAccessor = null" +
            content[close..];

        var classMatch = ClassDeclarationRegex().Match(updated);
        var openBrace = updated.IndexOf('{', classMatch.Index);
        if (openBrace < 0)
        {
            return null;
        }

        var field = eol + eol +
            "    private readonly ITenantContextAccessor _tenantContextAccessor;" +
            eol;
        var insertion = openBrace + 1;
        var withField = updated[..insertion] + field + updated[insertion..];

        var bodyStart = withField.IndexOf('{', index);
        if (bodyStart < 0)
        {
            return null;
        }

        var assignment = eol +
            "        _tenantContextAccessor = tenantContextAccessor " +
            "?? EmptyTenantContextAccessor.Instance;" +
            eol;
        var bodyInsertion = bodyStart + 1;
        var lineStart = withField.LastIndexOf('\n', bodyInsertion - 1) + 1;
        var prefix = string.IsNullOrWhiteSpace(withField[lineStart..bodyInsertion])
            ? string.Empty
            : eol;

        return withField[..bodyInsertion] + prefix + assignment +
            withField[bodyInsertion..];
    }

    private static string? InsertDbSet(string content, string contextName, string eol)
    {
        const string fieldAnchor = "private readonly ITenantContextAccessor _tenantContextAccessor;";
        var anchorIndex = content.IndexOf(fieldAnchor, StringComparison.Ordinal);
        var insertion = anchorIndex >= 0
            ? anchorIndex + fieldAnchor.Length
            : FindClassOpenBrace(content) + 1;

        if (insertion <= 0)
        {
            return null;
        }

        var lineStart = content.LastIndexOf('\n', insertion - 1) + 1;
        var alreadyOnNewLine = string.IsNullOrWhiteSpace(content[lineStart..insertion]);
        var block = (alreadyOnNewLine ? string.Empty : eol) +
            "    public DbSet<Tenant> Tenants => Set<Tenant>();" +
            eol;

        return content[..insertion] + block + content[insertion..];
    }

    private static int FindClassOpenBrace(string content)
    {
        var classMatch = ClassDeclarationRegex().Match(content);

        return classMatch.Success
            ? content.IndexOf('{', classMatch.Index)
            : -1;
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
            eol + indent +
            "modelBuilder.ApplyLaranetMultiTenancy(_tenantContextAccessor);" +
            content[insertion..];
    }

    [GeneratedRegex(@"\bclass\s+[A-Za-z_][A-Za-z0-9_]*\b[^{;]*", RegexOptions.Singleline)]
    private static partial Regex ClassDeclarationRegex();
}
