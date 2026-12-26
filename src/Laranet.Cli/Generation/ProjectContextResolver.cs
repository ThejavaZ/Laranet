using System.Text.RegularExpressions;

namespace Laranet.Cli.Generation;

/// <summary>
/// Resolves the primary DbContext name from a generated application's configuration.
/// </summary>
internal static partial class ProjectContextResolver
{
    public static string ResolveContextName(string projectDirectory)
    {
        var databaseConfig = Path.Combine(projectDirectory, "Config", "DatabaseConfig.cs");

        if (File.Exists(databaseConfig))
        {
            var match = ContextRegex().Match(File.ReadAllText(databaseConfig));

            if (match.Success)
            {
                return match.Groups["name"].Value;
            }
        }

        return "AppDbContext";
    }

    [GeneratedRegex(@"AddDbContext<(?<name>[A-Za-z_][A-Za-z0-9_]*)>")]
    private static partial Regex ContextRegex();
}
