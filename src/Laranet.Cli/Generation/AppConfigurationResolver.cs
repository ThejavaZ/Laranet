using System.Text.Json;
using System.Xml.Linq;

namespace Laranet.Cli.Generation;

/// <summary>
/// Resolves a generated application's configuration the way the app does at runtime:
/// environment variables, then user-secrets, then <c>appsettings.json</c>.
/// </summary>
internal static class AppConfigurationResolver
{
    /// <summary>
    /// Gets one configuration value.
    /// </summary>
    /// <param name="projectDirectory">The project directory.</param>
    /// <param name="key">The configuration key, such as <c>Auth:Secret</c>.</param>
    /// <param name="environmentKey">The matching environment variable name.</param>
    /// <returns>The resolved value, or <see langword="null"/>.</returns>
    public static string? Get(string projectDirectory, string key, string environmentKey)
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(environmentKey);

        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var fromSecrets = ReadUserSecret(projectDirectory, key);

        if (!string.IsNullOrWhiteSpace(fromSecrets))
        {
            return fromSecrets;
        }

        return ReadAppSetting(projectDirectory, key);
    }

    /// <summary>
    /// Reads the user-secrets identifier declared by the project.
    /// </summary>
    /// <param name="projectDirectory">The project directory.</param>
    /// <returns>The identifier, or <see langword="null"/>.</returns>
    public static string? ReadSecretsId(string projectDirectory)
    {
        var projectFile = Directory
            .EnumerateFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal)
            .FirstOrDefault();

        if (projectFile is null)
        {
            return null;
        }

        try
        {
            var value = XDocument.Load(projectFile)
                .Descendants()
                .FirstOrDefault(element => element.Name.LocalName == "UserSecretsId")?.Value;

            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
    }

    private static string? ReadUserSecret(string projectDirectory, string key)
    {
        var secretsId = ReadSecretsId(projectDirectory);

        if (string.IsNullOrWhiteSpace(secretsId))
        {
            return null;
        }

        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".microsoft",
            "usersecrets",
            secretsId,
            "secrets.json");

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));

            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty(key, out var value) &&
                value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadAppSetting(string projectDirectory, string key)
    {
        var path = Path.Combine(projectDirectory, "appsettings.json");

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement current = document.RootElement;

            foreach (var segment in key.Split(':', StringSplitOptions.RemoveEmptyEntries))
            {
                if (current.ValueKind != JsonValueKind.Object ||
                    !current.TryGetProperty(segment, out var next))
                {
                    return null;
                }

                current = next;
            }

            return current.ValueKind switch
            {
                JsonValueKind.String => current.GetString(),
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                _ => current.ToString(),
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
