using Laranet.Cli.Generation;

namespace Laranet.Cli;

/// <summary>
/// Prompts the user for values when a command runs in interactive mode.
/// </summary>
internal sealed class ConsoleInteraction(TextReader input, TextWriter output)
{
    private static volatile bool cancellationRequested;

    /// <summary>Whether Ctrl+C was pressed during an interactive session.</summary>
    public static bool CancellationRequested => cancellationRequested;

    /// <summary>Requests clean cancellation of the current interactive session.</summary>
    public static void RequestCancellation() => cancellationRequested = true;

    /// <summary>Resets the process-local cancellation marker before a new invocation.</summary>
    public static void ResetCancellation() => cancellationRequested = false;

    /// <summary>
    /// Prompts until the user provides a value accepted by <paramref name="parse"/>.
    /// </summary>
    /// <typeparam name="T">The parsed value type.</typeparam>
    /// <param name="prompt">The prompt text.</param>
    /// <param name="parse">Validates and converts the entered value.</param>
    /// <returns>The parsed value.</returns>
    /// <exception cref="CliException">The input ended before a value was provided.</exception>
    public T AskUntil<T>(string prompt, Func<string, T> parse)
    {
        while (true)
        {
            var value = Ask(prompt);

            if (value is null)
            {
                throw new CliException("Interactive input ended unexpectedly.");
            }

            try
            {
                return parse(value);
            }
            catch (CliException exception)
            {
                output.WriteLine($"error: {exception.Message}");
            }
        }
    }

    /// <summary>
    /// Displays a numbered choice list with the default marked and asks the user to
    /// pick a number or a value. Enter accepts the default.
    /// </summary>
    /// <typeparam name="T">The selected value type.</typeparam>
    /// <param name="title">The question title.</param>
    /// <param name="choices">The available choices, in display order.</param>
    /// <param name="defaultValue">The default value, shown with an asterisk.</param>
    /// <param name="prompt">The input prompt, shown after the list.</param>
    /// <param name="parse">Converts a choice value into <typeparamref name="T"/>.</param>
    /// <returns>The selected value.</returns>
    public T AskChoice<T>(
        string title,
        IReadOnlyList<Choice> choices,
        string defaultValue,
        string prompt,
        Func<string, T> parse)
    {
        output.WriteLine(title);

        for (var index = 0; index < choices.Count; index++)
        {
            var choice = choices[index];
            var marker = string.Equals(choice.Value, defaultValue, StringComparison.OrdinalIgnoreCase)
                ? "*"
                : " ";
            var line = $"  {marker} {index + 1}) {choice.Label}";

            if (!string.IsNullOrWhiteSpace(choice.Description))
            {
                line += $" — {choice.Description}";
            }

            output.WriteLine(line);
        }

        return AskUntil(prompt, value =>
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return parse(defaultValue);
            }

            if (int.TryParse(value, out var number) && number >= 1 && number <= choices.Count)
            {
                return parse(choices[number - 1].Value);
            }

            return parse(value);
        });
    }

    /// <summary>
    /// Writes an informational note before a question.
    /// </summary>
    /// <param name="note">The note text.</param>
    public void AskChoiceNote(string note)
    {
        output.WriteLine(note);
    }

    /// <summary>
    /// Prompts for a template, using <c>laranet</c> when the user accepts the default.
    /// </summary>
    /// <returns>The selected template.</returns>
    public ProjectTemplate AskTemplate()
    {
        return AskUntil(
            $"Template [{string.Join('/', ProjectTemplates.Names)}] (laranet): ",
            ProjectTemplates.Parse);
    }

    /// <summary>
    /// Prompts for the packages to reference, accepting an empty answer for none.
    /// </summary>
    /// <returns>The selected package identifiers.</returns>
    public IReadOnlyList<string> AskPackages()
    {
        return AskUntil(
            $"Packages [{string.Join(',', PackageCatalog.Names)}] (none): ",
            value => PackageCatalog.Parse([value]));
    }

    /// <summary>
    /// Prompts for a project layout, using <c>project</c> when the user accepts the default.
    /// </summary>
    /// <returns>The selected layout.</returns>
    public ProjectLayout AskLayout()
    {
        return AskUntil(
            "Layout [project/repository] (project): ",
            value => ProjectLayoutParser.Parse(
                string.IsNullOrWhiteSpace(value) ? "project" : value));
    }

    /// <summary>
    /// Prompts for a database provider, using <c>sqlite</c> when the user accepts the default.
    /// </summary>
    /// <returns>The selected provider.</returns>
    public DatabaseProvider AskDatabase()
    {
        return AskUntil(
            $"Database [{string.Join('/', DatabaseProviderCatalog.Names)}] (sqlite): ",
            DatabaseProviderCatalog.Parse);
    }

    /// <summary>
    /// Prompts for a CRUD profile, using <c>simple</c> when the user accepts the default.
    /// </summary>
    /// <returns>The selected profile.</returns>
    public CrudProfile AskCrudProfile()
    {
        return AskUntil(
            $"Profile [{string.Join('/', CrudProfileParser.Names)}] (simple): ",
            value => CrudProfileParser.Parse(
                string.IsNullOrWhiteSpace(value) ? "simple" : value));
    }

    /// <summary>
    /// Asks a yes/no question. Only <c>y</c> and <c>yes</c> are accepted.
    /// </summary>
    /// <param name="prompt">The prompt text.</param>
    /// <returns><see langword="true"/> when the user confirms.</returns>
    public bool Confirm(string prompt)
    {
        var value = Ask(prompt);

        return value is not null
            && (value.Equals("y", StringComparison.OrdinalIgnoreCase)
                || value.Equals("yes", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Asks a yes/no question whose default is yes. Enter or end of input accepts it;
    /// an explicit <c>n</c> or <c>no</c> declines.
    /// </summary>
    /// <param name="prompt">The prompt text, including the default marker.</param>
    /// <returns><see langword="true"/> unless the user explicitly declined.</returns>
    public bool ConfirmDefaultYes(string prompt)
    {
        if (cancellationRequested)
        {
            throw new OperationCanceledException();
        }

        output.Write(prompt);
        output.Flush();

        var value = input.ReadLine()?.Trim();

        return string.IsNullOrWhiteSpace(value)
            || value.Equals("y", StringComparison.OrdinalIgnoreCase)
            || value.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }

    private string? Ask(string prompt)
    {
        if (cancellationRequested)
        {
            throw new OperationCanceledException();
        }

        output.Write(prompt);
        output.Flush();

        return input.ReadLine()?.Trim();
    }
}

/// <summary>
/// One selectable option in an interactive choice list.
/// </summary>
/// <param name="Value">The underlying value.</param>
/// <param name="Label">The visible label.</param>
/// <param name="Description">An optional one-line explanation.</param>
internal sealed record Choice(string Value, string Label, string Description = "");
