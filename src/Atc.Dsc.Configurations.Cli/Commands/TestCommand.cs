namespace Atc.Dsc.Configurations.Cli.Commands;

/// <summary>
/// <c>atc-dsc test &lt;profiles&gt;</c> — runs <c>dsc config test</c>
/// against one or more profiles and reports per-resource compliance state.
/// Read-only — does not modify the system.
/// </summary>
/// <param name="repository">The repository that provides the DSC profiles.</param>
/// <param name="dscClient">The client that runs DSC operations with the DSC v3 CLI.</param>
/// <param name="jsonOptions">The options for the <c>--json</c> output.</param>
/// <param name="console">The console to write to.</param>
public sealed class TestCommand(
    IProfileRepository repository,
    IDscClient dscClient,
    JsonSerializerOptions jsonOptions,
    IAnsiConsole console)
    : AsyncCommand<TestCommandSettings>
{
    /// <inheritdoc />
    public override async Task<int> ExecuteAsync(
        Spectre.Console.Cli.CommandContext context,
        TestCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await ConsoleHelper.WriteHeaderAsync(settings.Json, cancellationToken);

        var results = new List<ExecutionResult>();
        var hasFailure = false;

        foreach (var profile in settings.Profiles)
        {
            var fileName = ProfileFileNameExtensions.ResolveFileName(profile);

            // With --json, nothing but the JSON document is written: no spinner.
            var tempPath = await RunWithStatusAsync(
                $"Downloading {profile}...",
                settings.Json,
                () => repository.DownloadToTempAsync(fileName, cancellationToken));

            var result = await RunWithStatusAsync(
                $"Testing {profile}...",
                settings.Json,
                () => dscClient.TestAsync(tempPath, cancellationToken));

            results.Add(result);

            if (result.Success)
            {
                continue;
            }

            hasFailure = true;

            if (!settings.Continue)
            {
                break;
            }
        }

        if (settings.Json)
        {
            await console.WriteJsonAsync(results, jsonOptions, cancellationToken);
        }
        else
        {
            RenderResults(results, settings.Verbose);
        }

        return hasFailure
            ? ConsoleExitStatusCodes.Failure
            : ConsoleExitStatusCodes.Success;
    }

    private Task<T> RunWithStatusAsync<T>(
        string status,
        bool json,
        Func<Task<T>> action)
        => json
            ? action()
            : console
                .Status()
                .Spinner(Spinner.Known.Dots)
                .StartAsync(status, _ => action());

    private void RenderResults(
        List<ExecutionResult> results,
        bool verbose)
    {
        foreach (var result in results)
        {
            var statusIcon = result.Success ? "[green]PASS[/]" : "[red]FAIL[/]";
            console.MarkupLine($"  {statusIcon} {result.ProfileName.EscapeMarkup()} [dim]({result.Duration.TotalSeconds:F1}s)[/]");

            if (!verbose && result.Success)
            {
                continue;
            }

            foreach (var res in result.Results)
            {
                var icon = res.State switch
                {
                    ResourceState.Compliant => "[green]\u2713[/]",
                    ResourceState.NonCompliant => "[yellow]![/]",
                    ResourceState.Changed => "[cyan]~[/]",
                    ResourceState.Executed => "[cyan]>[/]",
                    ResourceState.Failed => "[red]\u2717[/]",
                    ResourceState.Skipped => "[dim]-[/]",
                    _ => "[dim]?[/]",
                };

                console.MarkupLine($"    {icon} {res.Name.EscapeMarkup()} [dim]{res.Type.EscapeMarkup()}[/]");

                if (res.ErrorMessage is not null)
                {
                    console.MarkupLine($"      [red]{res.ErrorMessage.EscapeMarkup()}[/]");
                }
            }
        }

        console.WriteLine();

        var total = results.Count;
        var passed = results.Count(r => r.Success);
        var failed = total - passed;

        console.MarkupLine($"  [bold]Results:[/] {passed} passed, {failed} failed, {total} total");
    }
}