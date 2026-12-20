using System.Diagnostics;

namespace Laranet.Cli.Commands;

/// <summary>
/// Runs <c>dotnet</c> commands for the migration CLI commands.
/// </summary>
internal sealed class DotNetProcessRunner : IMigrationProcessRunner
{
    /// <inheritdoc />
    public int Run(
        string arguments,
        string workingDirectory,
        TextWriter output,
        TextWriter error,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        foreach (var argument in arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (environment is not null)
        {
            foreach (var (key, value) in environment)
            {
                startInfo.Environment[key] = value;
            }
        }

        using var process = Process.Start(startInfo)
            ?? throw new CliException($"Could not start 'dotnet {arguments}'.");

        process.OutputDataReceived += (_, data) =>
        {
            if (data.Data is not null)
            {
                output.WriteLine(data.Data);
            }
        };
        process.ErrorDataReceived += (_, data) =>
        {
            if (data.Data is not null)
            {
                error.WriteLine(data.Data);
            }
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();

        return process.ExitCode;
    }
}
