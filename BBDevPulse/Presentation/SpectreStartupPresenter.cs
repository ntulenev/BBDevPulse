using System.Reflection;

using Spectre.Console;

namespace BBDevPulse.Presentation;

/// <summary>
/// Displays the application identity before any startup prompts or report output.
/// </summary>
internal static class SpectreStartupPresenter
{
    /// <summary>
    /// Writes the startup banner and the running application's version.
    /// </summary>
    public static void Render()
    {
        var width = AnsiConsole.Profile.Width;

        if (width >= WIDE_LAYOUT_WIDTH)
        {
            // Bars and a heartbeat are the two distinctive shapes in the repository logo.
            AnsiConsole.MarkupLine("[green]    ▂   ▄   ▆   █             ╱╲[/]");
            AnsiConsole.MarkupLine("[green]    █   █   █   █   ─────────╯  ╲  ╱╲[/]");
            AnsiConsole.MarkupLine("[green]    █   █   █   █                 ╲╱  ╲────[/]");
            AnsiConsole.MarkupLine("[green]    ────────────────────────────────────────[/]");
            AnsiConsole.Write(new FigletText("BBDevPulse").Color(Color.Green));
            AnsiConsole.MarkupLine("[grey]    Bitbucket pull requests, reviews, and developer activity.[/]");
            AnsiConsole.MarkupLine("[grey]    Console metrics and HTML/PDF reports.[/]");
        }
        else
        {
            AnsiConsole.MarkupLine("[green]  ▂ ▄ ▆ █    ───╱╲╱╲───[/]");
            AnsiConsole.MarkupLine("[bold green]  BBDevPulse[/]");
            AnsiConsole.MarkupLine("[grey]  Bitbucket PR and review analytics.[/]");
            AnsiConsole.MarkupLine("[grey]  Console, HTML and PDF reports.[/]");
        }

        var assembly = typeof(SpectreStartupPresenter).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split(VERSION_METADATA_SEPARATOR)[0] ?? "unknown";
        AnsiConsole.WriteLine($"  Version {version}");
        AnsiConsole.WriteLine();
    }

    private const int WIDE_LAYOUT_WIDTH = 80;

    private const char VERSION_METADATA_SEPARATOR = '+';
}
