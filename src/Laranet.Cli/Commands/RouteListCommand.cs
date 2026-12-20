using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the command that lists the routes declared in a project.
/// </summary>
internal static class RouteListCommand
{
    /// <summary>
    /// Creates the <c>route:list</c> command.
    /// </summary>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output, TextWriter error)
    {
        var path = new Option<string>("--path", "-p")
        {
            Description = "The project directory to inspect. Defaults to the current directory.",
            DefaultValueFactory = _ => ".",
        };
        var json = new Option<bool>("--json")
        {
            Description = "Writes the routes as JSON.",
        };

        var command = new Command(
            "route:list",
            "Lists the routes declared in Routes/Web.cs and Routes/Api.cs.");

        command.Options.Add(path);
        command.Options.Add(json);

        command.SetAction(parseResult =>
            RouteListRunner.Run(parseResult, path, json, output, error));

        return command;
    }
}
