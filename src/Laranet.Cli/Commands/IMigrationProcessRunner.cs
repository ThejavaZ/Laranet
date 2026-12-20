namespace Laranet.Cli.Commands;

/// <summary>
/// Runs the external processes used by the migration commands.
/// </summary>
internal interface IMigrationProcessRunner
{
    /// <summary>
    /// Runs a command in a directory and forwards its output.
    /// </summary>
    /// <param name="arguments">The arguments passed to <c>dotnet</c>.</param>
    /// <param name="workingDirectory">The working directory.</param>
    /// <param name="output">The standard output writer.</param>
    /// <param name="error">The standard error writer.</param>
    /// <param name="environment">Optional environment variables for the process.</param>
    /// <returns>The process exit code.</returns>
    int Run(
        string arguments,
        string workingDirectory,
        TextWriter output,
        TextWriter error,
        IReadOnlyDictionary<string, string>? environment = null);
}
