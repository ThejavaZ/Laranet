using System.CommandLine;
using System.Text.Json;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>route:list</c> from parsed command-line input.
/// </summary>
internal static class RouteListRunner
{
    /// <summary>
    /// Runs the command, reporting expected failures to the error writer.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="pathOption">The path option.</param>
    /// <param name="jsonOption">The JSON option.</param>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <returns>The exit code.</returns>
    public static int Run(
        ParseResult parseResult,
        Option<string> pathOption,
        Option<bool> jsonOption,
        TextWriter output,
        TextWriter error)
    {
        return CliGuard.Run(
            () => Execute(parseResult, pathOption, jsonOption, output),
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        Option<string> pathOption,
        Option<bool> jsonOption,
        TextWriter output)
    {
        var target = Path.GetFullPath(parseResult.GetValue(pathOption) ?? ".");
        var projectFile = ResolveProject(target);
        var projectDirectory = Path.GetDirectoryName(projectFile)!;
        var entries = new List<RouteListEntry>();

        foreach (var name in new[] { "Web.cs", "Api.cs" })
        {
            var file = FindRouteFile(projectDirectory, name);

            if (file is not null)
            {
                entries.AddRange(RouteListParser.Parse(File.ReadAllText(file), name));
            }
        }

        if (parseResult.GetValue(jsonOption))
        {
            output.WriteLine(JsonSerializer.Serialize(
                entries,
                new JsonSerializerOptions { WriteIndented = true }));

            return 0;
        }

        Print(target, entries, output);

        return 0;
    }

    private static string ResolveProject(string target)
    {
        if (File.Exists(target) &&
            string.Equals(Path.GetExtension(target), ".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return target;
        }

        if (Directory.Exists(target))
        {
            var project = Directory
                .GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.Ordinal)
                .FirstOrDefault();

            if (project is not null)
            {
                return project;
            }

            var sourceDirectory = Path.Combine(target, "src");

            if (Directory.Exists(sourceDirectory))
            {
                project = Directory
                    .GetFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .FirstOrDefault();

                if (project is not null)
                {
                    return project;
                }
            }
        }

        throw new CliException(
            $"No project found in '{target}'. Pass --path with a project directory.");
    }

    private static string? FindRouteFile(string projectDirectory, string name)
    {
        var direct = Path.Combine(projectDirectory, "Routes", name);

        if (File.Exists(direct))
        {
            return direct;
        }

        return Directory
            .EnumerateFiles(projectDirectory, name, SearchOption.AllDirectories)
            .FirstOrDefault(path =>
                !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
    }

    private static void Print(string target, IReadOnlyList<RouteListEntry> entries, TextWriter output)
    {
        CliStyle.WriteHeader(output, $"Routes in {target}:");
        output.WriteLine();

        if (entries.Count == 0)
        {
            output.WriteLine("No routes declared in Routes/Web.cs or Routes/Api.cs.");
            return;
        }

        var methodWidth = Math.Max("METHOD".Length, entries.Max(entry => entry.Method.Length));
        var pathWidth = Math.Max("PATH".Length, entries.Max(entry => entry.Path.Length));
        var nameWidth = Math.Max(
            "NAME".Length,
            entries.Max(entry => (entry.Name ?? "-").Length));

        output.WriteLine(
            $"{"METHOD".PadRight(methodWidth)}  {"PATH".PadRight(pathWidth)}  " +
            $"{"NAME".PadRight(nameWidth)}  SOURCE");

        foreach (var entry in entries)
        {
            output.WriteLine(
                $"{entry.Method.PadRight(methodWidth)}  {entry.Path.PadRight(pathWidth)}  " +
                $"{(entry.Name ?? "-").PadRight(nameWidth)}  {entry.Source}");
        }
    }
}
