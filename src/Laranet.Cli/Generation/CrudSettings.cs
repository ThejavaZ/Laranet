using System.Text.Json;

namespace Laranet.Cli.Generation;

/// <summary>
/// Explicit convention settings for generators, covering the names that source
/// introspection cannot infer safely.
/// </summary>
/// <param name="KeyProperty">The property treated as the entity key.</param>
/// <param name="ServerManagedProperties">Properties excluded from request DTOs.</param>
/// <param name="SoftDeleteProperty">The property set to mark a row as deleted.</param>
/// <param name="DeletedAtProperty">The property holding the deletion timestamp.</param>
internal sealed record CrudSettings(
    string? KeyProperty,
    IReadOnlyList<string> ServerManagedProperties,
    string? SoftDeleteProperty,
    string? DeletedAtProperty)
{
    /// <summary>
    /// Gets the settings used when no <c>.laranet/crud.json</c> is present.
    /// </summary>
    public static CrudSettings Default { get; } = new(null, [], null, null);

    /// <summary>
    /// Gets the server-managed names that are always excluded, whatever the file says.
    /// </summary>
    public static IReadOnlyList<string> BuiltInServerManagedProperties { get; } =
        ["CreatedAt", "UpdatedAt"];

    private static readonly string[] SettingNames =
    [
        "keyProperty",
        "serverManagedProperties",
        "softDeleteProperty",
        "deletedAtProperty",
    ];

    /// <summary>
    /// Gets the effective key property name.
    /// </summary>
    public string EffectiveKey => KeyProperty ?? "Id";

    /// <summary>
    /// Gets the effective soft-delete property name.
    /// </summary>
    public string EffectiveSoftDelete => SoftDeleteProperty ?? "IsDeleted";

    /// <summary>
    /// Gets the effective soft-delete timestamp property name.
    /// </summary>
    public string EffectiveDeletedAt => DeletedAtProperty ?? "DeletedAt";

    /// <summary>
    /// Gets a value indicating whether the settings explicitly declare soft delete.
    /// </summary>
    public bool DeclaresSoftDelete =>
        SoftDeleteProperty is not null || DeletedAtProperty is not null;

    /// <summary>
    /// Loads settings from the nearest <c>.laranet/crud.json</c>, walking up from the
    /// output directory the same way template discovery does.
    /// </summary>
    /// <param name="outputDirectory">The directory where code will be generated.</param>
    /// <returns>The configured settings, or <see cref="Default"/> when no file exists.</returns>
    /// <exception cref="CliException">The file exists but cannot be parsed.</exception>
    public static CrudSettings Load(string outputDirectory)
    {
        var path = Find(outputDirectory);

        if (path is null)
        {
            return Default;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));

            return Read(document.RootElement, path);
        }
        catch (JsonException exception)
        {
            throw new CliException(
                $"'{path}' is not valid JSON: {exception.Message}");
        }
        catch (IOException exception)
        {
            throw new CliException(
                $"Could not read '{path}': {exception.Message}");
        }
    }

    /// <summary>
    /// Returns a value indicating whether a property is managed by the database or
    /// the conventions rather than by the client.
    /// </summary>
    /// <remarks>
    /// Configured names are added to the built-in ones, so a file that only overrides
    /// the key cannot accidentally expose audit timestamps in request DTOs.
    /// </remarks>
    public bool IsServerManaged(string propertyName) =>
        string.Equals(propertyName, EffectiveKey, StringComparison.Ordinal) ||
        BuiltInServerManagedProperties.Contains(propertyName, StringComparer.OrdinalIgnoreCase) ||
        ServerManagedProperties.Contains(propertyName, StringComparer.OrdinalIgnoreCase) ||
        IsSoftDeleteState(propertyName);

    /// <summary>
    /// Returns a value indicating whether a property holds soft-delete state.
    /// </summary>
    public bool IsSoftDeleteState(string propertyName) =>
        string.Equals(propertyName, EffectiveSoftDelete, StringComparison.Ordinal) ||
        string.Equals(propertyName, EffectiveDeletedAt, StringComparison.Ordinal);

    private static string? Find(string outputDirectory)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(outputDirectory));

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, ".laranet", "crud.json");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static CrudSettings Read(JsonElement root, string path)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new CliException($"'{path}' must contain a JSON object.");
        }

        string? keyProperty = null;
        string? softDeleteProperty = null;
        string? deletedAtProperty = null;
        IReadOnlyList<string> serverManaged = [];

        foreach (var property in root.EnumerateObject())
        {
            switch (property.Name)
            {
                case "keyProperty":
                    keyProperty = ReadName(property.Value, path, property.Name);
                    break;
                case "softDeleteProperty":
                    softDeleteProperty = ReadName(property.Value, path, property.Name);
                    break;
                case "deletedAtProperty":
                    deletedAtProperty = ReadName(property.Value, path, property.Name);
                    break;
                case "serverManagedProperties":
                    serverManaged = ReadNames(property.Value, path, property.Name);
                    break;
                default:
                    throw new CliException(
                        $"Unknown setting '{property.Name}' in '{path}'. " +
                        $"Supported settings: {string.Join(", ", SettingNames)}.");
            }
        }

        return new CrudSettings(
            keyProperty,
            serverManaged,
            softDeleteProperty,
            deletedAtProperty);
    }

    private static string ReadName(JsonElement value, string path, string name)
    {
        if (value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw new CliException(
                $"Setting '{name}' in '{path}' must be a non-empty string.");
        }

        return value.GetString()!;
    }

    private static IReadOnlyList<string> ReadNames(
        JsonElement value,
        string path,
        string name)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new CliException(
                $"Setting '{name}' in '{path}' must be an array of strings.");
        }

        var names = value
            .EnumerateArray()
            .Select(item => ReadName(item, path, name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (names.Length == 0)
        {
            throw new CliException(
                $"Setting '{name}' in '{path}' must contain at least one property name.");
        }

        return names;
    }
}
