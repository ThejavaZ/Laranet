namespace Laranet.Cli.Generation;

/// <summary>
/// Normalizes names that may contain Razor route segments.
/// </summary>
internal static class RouteNameParser
{
    /// <summary>
    /// Converts a slash-separated name into normalized path segments.
    /// </summary>
    /// <param name="value">The raw name, such as <c>Products/Index</c>.</param>
    /// <returns>The normalized path, using forward slashes.</returns>
    /// <exception cref="CliException">No valid segment was supplied.</exception>
    public static string NormalizePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new CliException("A name is required.");
        }

        var segments = value.Trim()
            .Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NameNormalizer.Normalize)
            .ToArray();

        if (segments.Length == 0)
        {
            throw new CliException("A name is required.");
        }

        return string.Join('/', segments);
    }
}
