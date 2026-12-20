using System.Text.RegularExpressions;

namespace Laranet.Cli.Commands;

/// <summary>
/// One route found in a route declaration file.
/// </summary>
/// <param name="method">The HTTP method, or <c>ANY</c> for a conventional route.</param>
/// <param name="path">The full declared path, including group prefixes.</param>
/// <param name="source">The file that declared the route.</param>
internal sealed class RouteListEntry(string method, string path, string source)
{
    /// <summary>Gets the HTTP method.</summary>
    public string Method { get; } = method;

    /// <summary>Gets the full declared path.</summary>
    public string Path { get; } = path;

    /// <summary>Gets the endpoint name, when one was set.</summary>
    public string? Name { get; set; }

    /// <summary>Gets the file that declared the route.</summary>
    public string Source { get; } = source;
}

/// <summary>
/// Reads route declarations from a C# source file without compiling or booting the app.
/// </summary>
/// <remarks>
/// The reader intentionally understands a small syntax: <c>Route.Get</c> and the other
/// HTTP helpers, <c>Route.Group</c>, native <c>MapGet</c> calls, <c>MapControllerRoute</c>,
/// <c>[HttpGet]</c> attributes, and <c>.Name(...)</c>. Dynamically built patterns are not
/// reported, which is documented as a limitation.
/// </remarks>
internal static partial class RouteListParser
{
    [GeneratedRegex(
        @"\b[A-Za-z_]\w*\.(?<method>Get|Post|Put|Patch|Delete)\s*\(\s*""(?<path>[^""]+)""",
        RegexOptions.CultureInvariant)]
    private static partial Regex RouteCall();

    [GeneratedRegex(
        @"\b(?:Route|group)\.Group\s*\(\s*""(?<prefix>[^""]+)""",
        RegexOptions.CultureInvariant)]
    private static partial Regex GroupCall();

    [GeneratedRegex(
        @"\b(?:app|endpoints)\.Map(?<method>Get|Post|Put|Patch|Delete)\s*\(\s*""(?<path>[^""]+)""",
        RegexOptions.CultureInvariant)]
    private static partial Regex MapCall();

    [GeneratedRegex(
        @"MapControllerRoute\s*\([^;]*?pattern\s*:\s*""(?<pattern>[^""]+)""",
        RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex ControllerRoute();

    [GeneratedRegex(
        @"\[Http(?<method>Get|Post|Put|Patch|Delete)\s*(?:\(\s*""?(?<path>[^"")]*)""?\s*\))?\]",
        RegexOptions.CultureInvariant)]
    private static partial Regex HttpAttribute();

    [GeneratedRegex(
        @"\.(?:Name|WithName)\s*\(\s*""(?<name>[^""]+)""",
        RegexOptions.CultureInvariant)]
    private static partial Regex NameCall();

    /// <summary>
    /// Extracts the routes declared in a source file.
    /// </summary>
    /// <param name="source">The source file contents.</param>
    /// <param name="sourceName">The file name shown in the report.</param>
    /// <returns>The routes, in declaration order.</returns>
    public static IReadOnlyList<RouteListEntry> Parse(string source, string sourceName)
    {
        var entries = new List<RouteListEntry>();

        foreach (Match match in ControllerRoute().Matches(source))
        {
            entries.Add(new RouteListEntry("ANY", match.Groups["pattern"].Value, sourceName));
        }

        var prefixes = new Stack<(string Prefix, int Depth)>();
        var depth = 0;
        string? pendingPrefix = null;
        RouteListEntry? lastEntry = null;

        foreach (var line in source.Split('\n'))
        {
            var group = GroupCall().Match(line);

            if (group.Success)
            {
                pendingPrefix = Combine(
                    CurrentPrefix(prefixes),
                    group.Groups["prefix"].Value);
            }

            var opens = Count(line, '{');
            var closes = Count(line, '}');
            var nextDepth = depth + opens - closes;

            if (pendingPrefix is not null && opens > closes)
            {
                prefixes.Push((pendingPrefix, nextDepth));
                pendingPrefix = null;
            }
            else if (nextDepth < depth)
            {
                while (prefixes.Count > 0 && prefixes.Peek().Depth > nextDepth)
                {
                    prefixes.Pop();
                }
            }

            depth = nextDepth;
            var prefix = CurrentPrefix(prefixes);
            var addedOnThisLine = false;

            foreach (Match match in RouteCall().Matches(line))
            {
                Add(
                    match.Groups["method"].Value.ToUpperInvariant(),
                    Combine(prefix, match.Groups["path"].Value));
                addedOnThisLine = true;
            }

            foreach (Match match in MapCall().Matches(line))
            {
                Add(
                    match.Groups["method"].Value.ToUpperInvariant(),
                    Combine(prefix, match.Groups["path"].Value));
                addedOnThisLine = true;
            }

            foreach (Match match in HttpAttribute().Matches(line))
            {
                Add(
                    match.Groups["method"].Value.ToUpperInvariant(),
                    Combine(prefix, match.Groups["path"].Value));
                addedOnThisLine = true;
            }

            var name = NameCall().Match(line);

            if (name.Success)
            {
                var entry = addedOnThisLine ? entries[^1] : lastEntry;

                if (entry is not null)
                {
                    entry.Name = name.Groups["name"].Value;
                }
            }

            void Add(string method, string path)
            {
                lastEntry = new RouteListEntry(method, path, sourceName);
                entries.Add(lastEntry);
            }
        }

        return entries;
    }

    private static string CurrentPrefix(Stack<(string Prefix, int Depth)> prefixes) =>
        prefixes.Count == 0 ? string.Empty : prefixes.Peek().Prefix;

    private static string Combine(string prefix, string pattern)
    {
        var left = prefix.TrimEnd('/');
        var right = pattern.TrimStart('/');

        if (left.Length == 0)
        {
            return "/" + right;
        }

        return right.Length == 0 ? left : $"{left}/{right}";
    }

    private static int Count(string value, char character)
    {
        var count = 0;

        foreach (var current in value)
        {
            if (current == character)
            {
                count++;
            }
        }

        return count;
    }
}
