namespace Laranet.Cli.Generation;

/// <summary>
/// Idempotent additive patches that wire multi-tenancy into an existing
/// <c>Program.cs</c> and optional <c>Config/MiddlewareConfig.cs</c>.
/// </summary>
internal static class MultiTenancyProgramPatcher
{
    private const string Registration =
        "builder.Services.AddMultiTenancyConfiguration(builder.Configuration);";
    private const string Middleware =
        "app.UseMiddleware<TenantResolutionMiddleware>();";
    private const string Using = "using Laranet.MultiTenancy;";

    public static IReadOnlyList<string> Patch(
        string outputDirectory,
        string projectDirectory,
        bool dryRun)
    {
        var changes = new List<string>();
        var programPath = Path.Combine(projectDirectory, "Program.cs");

        if (File.Exists(programPath))
        {
            if (PatchRegistration(programPath, dryRun))
            {
                changes.Add("Program.cs: AddMultiTenancyConfiguration");
            }
        }

        var middlewarePath = Path.Combine(outputDirectory, "Config", "MiddlewareConfig.cs");
        var target = File.Exists(middlewarePath) ? middlewarePath : programPath;

        if (File.Exists(target))
        {
            if (PatchMiddleware(target, dryRun))
            {
                changes.Add($"{Path.GetFileName(target)}: TenantResolutionMiddleware");
            }
        }

        return changes;
    }

    private static bool PatchRegistration(string filePath, bool dryRun)
    {
        var content = File.ReadAllText(filePath);

        if (content.Contains(Registration, StringComparison.Ordinal))
        {
            return false;
        }

        const string anchor = "var app = builder.Build();";
        var index = content.IndexOf(anchor, StringComparison.Ordinal);

        if (index < 0)
        {
            return false;
        }

        var lineStart = content.LastIndexOf('\n', index - 1) + 1;
        var indent = content[lineStart..index];
        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var updated = content[..lineStart] +
            indent + Registration + eol + eol +
            content[lineStart..];

        if (!dryRun)
        {
            File.WriteAllText(filePath, updated);
        }

        return true;
    }

    private static bool PatchMiddleware(string filePath, bool dryRun)
    {
        var content = File.ReadAllText(filePath);

        if (content.Contains(Middleware, StringComparison.Ordinal))
        {
            return false;
        }

        var candidates = new[]
        {
            "app.Use(PopulateIdentityCookieAsync);",
            "app.UseAuthentication();",
            "app.UseAuthorization();",
        };

        string? call = null;
        var index = -1;

        foreach (var candidate in candidates)
        {
            var found = content.IndexOf(candidate, StringComparison.Ordinal);

            if (found >= 0)
            {
                call = candidate;
                index = found;
                break;
            }
        }

        if (call is null)
        {
            return false;
        }

        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lineStart = content.LastIndexOf('\n', index) + 1;
        var indent = content[lineStart..index];
        var lineEnd = content.IndexOf('\n', index);
        if (lineEnd < 0)
        {
            lineEnd = content.Length;
        }

        var updated = content[..(lineEnd + (lineEnd < content.Length ? 1 : 0))] +
            indent + Middleware + eol +
            content[(lineEnd + (lineEnd < content.Length ? 1 : 0))..];

        if (!content.Contains(Using, StringComparison.Ordinal))
        {
            updated = InsertUsing(updated, Using, eol);
        }

        if (!dryRun)
        {
            File.WriteAllText(filePath, updated);
        }

        return true;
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
}
