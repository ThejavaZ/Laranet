using System.Text;
using Laranet.Cli;

namespace Laranet.Cli.Generation;

/// <summary>
/// Writes a generation plan to disk or prints its intended actions.
/// </summary>
internal sealed class GenerationWriter(
    TextWriter output,
    TextWriter error,
    string displayBaseDirectory,
    ConsoleInteraction? interaction = null)
{
    private static readonly Encoding Utf8WithoutBom = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Writes a generation plan to disk, or reports its intended actions.
    /// </summary>
    /// <param name="plan">The files to write.</param>
    /// <param name="options">The overwrite and dry-run behavior.</param>
    /// <returns><c>0</c> when the plan was written or previewed; otherwise, an error code.</returns>
    public int Write(GenerationPlan plan, GenerationOptions options)
    {
        var force = options.Force;
        var manifest = GenerationManifest.Load(displayBaseDirectory);

        var states = plan.Files
            .Select(file => new PlanFile(file, Classify(manifest, file)))
            .ToArray();

        var blocking = states
            .Where(state => state.State is FileState.Untracked or FileState.Edited)
            .ToArray();

        if (blocking.Length > 0 && !force)
        {
            if (interaction is null)
            {
                foreach (var state in blocking)
                {
                    error.WriteLine(
                        $"error: {DisplayPath(state.File.Path)} {DescribeConflict(state.State)} " +
                        "Use --force to overwrite.");
                }

                return 1;
            }

            output.WriteLine("The following files already exist:");

            foreach (var state in blocking)
            {
                output.WriteLine($"  {DisplayPath(state.File.Path)}");
            }

            if (!interaction.Confirm("Overwrite them? [y/N] "))
            {
                error.WriteLine("error: cancelled.");

                return 1;
            }
        }

        if (options.DryRun)
        {
            var entries = states
                .Select(state => (Path: state.File.Path, Relative: DisplayPath(state.File.Path), Exists: state.State != FileState.Missing))
                .OrderBy(entry => entry.Relative, StringComparer.Ordinal)
                .ToArray();

            output.WriteLine("Dry run:");

            RenderTree(output, entries);

            ReportCount(
                output,
                states.Count(state => state.State == FileState.Missing),
                "created");
            ReportCount(
                output,
                states.Count(state => state.State == FileState.Untouched),
                "regenerated");
            ReportCount(
                output,
                states.Count(state => state.State is FileState.Edited or FileState.Untracked),
                "overwritten");

            return 0;
        }

        foreach (var state in states)
        {
            var directory = Path.GetDirectoryName(state.File.Path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (state.File.Bytes is { } bytes)
            {
                File.WriteAllBytes(state.File.Path, bytes);
            }
            else
            {
                File.WriteAllText(state.File.Path, state.File.Content, Utf8WithoutBom);
            }
            manifest.Record(displayBaseDirectory, state.File.Path);

            output.WriteLine(
                $"{DescribeOutcome(state.State)}      {DisplayPath(state.File.Path)}");
        }

        if (plan.Files.Count > 0)
        {
            manifest.Save(displayBaseDirectory);
            output.WriteLine();
            CliStyle.WriteNextStep(output, "run `dotnet build` to verify the generated code.");
        }

        return 0;
    }

    private FileState Classify(GenerationManifest manifest, GeneratedFile file)
    {
        if (!File.Exists(file.Path))
        {
            return FileState.Missing;
        }

        var recorded = manifest.GetHash(displayBaseDirectory, file.Path);

        if (recorded is null)
        {
            return FileState.Untracked;
        }

        return string.Equals(
            recorded,
            GenerationManifest.HashFile(file.Path),
            StringComparison.OrdinalIgnoreCase)
            ? FileState.Untouched
            : FileState.Edited;
    }

    private static string DescribeConflict(FileState state) =>
        state == FileState.Edited
            ? "already exists and was modified since it was generated."
            : "already exists.";

    private static string DescribeOutcome(FileState state) =>
        state switch
        {
            FileState.Missing => "created",
            FileState.Untouched => "regenerated",
            _ => "overwrote",
        };

    private static void ReportCount(TextWriter output, int count, string verb)
    {
        if (count > 0)
        {
            output.WriteLine($"{count} file(s) would be {verb}.");
        }
    }

    private enum FileState
    {
        Missing,
        Untouched,
        Edited,
        Untracked,
    }

    private sealed record PlanFile(GeneratedFile File, FileState State);

    private static void RenderTree(
        TextWriter output,
        IReadOnlyList<(string Path, string Relative, bool Exists)> entries)
    {
        var root = new TreeNode(string.Empty);

        foreach (var entry in entries)
        {
            var segments = entry.Relative.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            var current = root;

            for (var i = 0; i < segments.Length; i++)
            {
                var isLastSegment = i == segments.Length - 1;
                var existing = current.Children.FirstOrDefault(child => child.Name == segments[i]);

                if (existing is null)
                {
                    existing = new TreeNode(segments[i])
                    {
                        IsFile = isLastSegment,
                        Exists = isLastSegment ? entry.Exists : false,
                    };
                    current.Children.Add(existing);
                }

                current = existing;
            }
        }

        SortTree(root);
        RenderNode(output, root, string.Empty, true);
    }

    private static void SortTree(TreeNode node)
    {
        node.Children.Sort((left, right) =>
        {
            var directoryComparison = left.IsFile.CompareTo(right.IsFile);

            if (directoryComparison != 0)
            {
                return directoryComparison;
            }

            return StringComparer.Ordinal.Compare(left.Name, right.Name);
        });

        foreach (var child in node.Children)
        {
            SortTree(child);
        }
    }

    private static void RenderNode(
        TextWriter output,
        TreeNode node,
        string prefix,
        bool isLast)
    {
        if (node.Name.Length > 0)
        {
            var connector = isLast ? "└── " : "├── ";
            var status = node.IsFile
                ? (node.Exists ? "would overwrite " : "would create ") : string.Empty;
            output.WriteLine($"{prefix}{connector}{status}{node.Name}");
        }

        var childPrefix = node.Name.Length == 0
            ? string.Empty
            : prefix + (isLast ? "    " : "│   ");

        for (var i = 0; i < node.Children.Count; i++)
        {
            RenderNode(output, node.Children[i], childPrefix, i == node.Children.Count - 1);
        }
    }

    private sealed class TreeNode(string name)
    {
        public string Name { get; } = name;

        public bool IsFile { get; set; }

        public bool Exists { get; set; }

        public List<TreeNode> Children { get; } = [];
    }

    private string DisplayPath(string path)
    {
        var relative = Path.GetRelativePath(displayBaseDirectory, path);

        return relative.StartsWith("..", StringComparison.Ordinal) ? path : relative;
    }
}
