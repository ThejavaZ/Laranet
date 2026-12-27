namespace Laranet.Cli.Generation;

/// <summary>
/// Represents a file to be generated.
/// </summary>
/// <param name="Path">The absolute destination path.</param>
/// <param name="Content">The file content, empty for binary files.</param>
/// <param name="Bytes">Optional binary content, written verbatim when present.</param>
internal sealed record GeneratedFile(string Path, string Content, byte[]? Bytes = null)
{
    /// <summary>
    /// Creates a binary file to be generated.
    /// </summary>
    public static GeneratedFile Binary(string path, byte[] bytes) =>
        new(path, string.Empty, bytes);
}
