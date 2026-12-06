using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Laranet.Cli.Generation;

/// <summary>
/// Records a hash for every file a generator wrote, so a later run can tell an
/// untouched generated file from one edited by hand.
/// </summary>
internal sealed class GenerationManifest
{
    private const int CurrentVersion = 1;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly Dictionary<string, string> hashes;

    public GenerationManifest(IReadOnlyDictionary<string, string>? hashes = null)
    {
        this.hashes = hashes is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(hashes, StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the number of recorded files.
    /// </summary>
    public int Count => hashes.Count;

    /// <summary>
    /// Returns the manifest path used for a project root.
    /// </summary>
    public static string GetPath(string baseDirectory) =>
        Path.Combine(baseDirectory, ".laranet", "manifest.json");

    /// <summary>
    /// Reads the manifest for a project root, or an empty one when it is missing
    /// or unreadable — a damaged manifest must never block generation.
    /// </summary>
    public static GenerationManifest Load(string baseDirectory)
    {
        var path = GetPath(baseDirectory);

        if (!File.Exists(path))
        {
            return new GenerationManifest();
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("files", out var files) ||
                files.ValueKind != JsonValueKind.Object)
            {
                return new GenerationManifest();
            }

            var hashes = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var entry in files.EnumerateObject())
            {
                if (entry.Value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(entry.Value.GetString()))
                {
                    hashes[entry.Name] = entry.Value.GetString()!;
                }
            }

            return new GenerationManifest(hashes);
        }
        catch (Exception exception) when (
            exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return new GenerationManifest();
        }
    }

    /// <summary>
    /// Returns the recorded hash for a file, or <see langword="null"/> when the file
    /// was never generated here.
    /// </summary>
    public string? GetHash(string baseDirectory, string filePath)
    {
        return hashes.TryGetValue(NormalizeKey(baseDirectory, filePath), out var hash)
            ? hash
            : null;
    }

    /// <summary>
    /// Records the current hash of a generated file.
    /// </summary>
    public void Record(string baseDirectory, string filePath)
    {
        hashes[NormalizeKey(baseDirectory, filePath)] = HashFile(filePath);
    }

    /// <summary>
    /// Writes the manifest next to the generated files.
    /// </summary>
    public void Save(string baseDirectory)
    {
        if (hashes.Count == 0)
        {
            return;
        }

        var path = GetPath(baseDirectory);
        var directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var ordered = hashes
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);

        File.WriteAllText(
            path,
            JsonSerializer.Serialize(
                new ManifestDocument { Version = CurrentVersion, Files = ordered },
                SerializerOptions),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>
    /// Returns the SHA-256 hash of a file on disk.
    /// </summary>
    public static string HashFile(string filePath) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(filePath)));

    private static string NormalizeKey(string baseDirectory, string filePath)
    {
        var relative = Path.GetRelativePath(baseDirectory, filePath);
        var normalized = relative.Replace(Path.DirectorySeparatorChar, '/');

        // Files outside the project root cannot be addressed relatively; keep them
        // addressable rather than colliding on a bare file name.
        return normalized.StartsWith("../", StringComparison.Ordinal) ||
            normalized == ".."
            ? filePath.Replace(Path.DirectorySeparatorChar, '/')
            : normalized;
    }

    private sealed class ManifestDocument
    {
        public int Version { get; set; }

        public Dictionary<string, string>? Files { get; set; }
    }
}
