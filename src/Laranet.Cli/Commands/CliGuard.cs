namespace Laranet.Cli.Commands;

/// <summary>
/// Runs a command action and turns expected failures into a single diagnostic line
/// and an exit code.
/// </summary>
/// <remarks>
/// Every command used to repeat this try/catch. Diagnostic commands use exit code 2
/// by convention, while generation commands use 1.
/// </remarks>
internal static class CliGuard
{
    /// <summary>
    /// Runs an action, reporting expected failures to the error writer.
    /// </summary>
    /// <param name="action">The command action.</param>
    /// <param name="error">The error writer.</param>
    /// <param name="exitCode">The exit code returned on failure.</param>
    /// <returns>The action's exit code, or <paramref name="exitCode"/> on failure.</returns>
    public static int Run(Func<int> action, TextWriter error, int exitCode = 1)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(error);

        try
        {
            return action();
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("error: cancelled.");

            return 130;
        }
        catch (CliException exception)
        {
            error.WriteLine($"error: {exception.Message}");

            return exitCode;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            error.WriteLine($"error: {exception.Message}");

            return exitCode;
        }
    }

    private static bool IsExpected(Exception exception) =>
        exception is IOException
            or UnauthorizedAccessException
            or ArgumentException
            or NotSupportedException
            or System.Xml.XmlException;
}
