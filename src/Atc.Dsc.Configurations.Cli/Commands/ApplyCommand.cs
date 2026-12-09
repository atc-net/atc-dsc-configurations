namespace Atc.Dsc.Configurations.Cli.Commands;

/// <summary>
/// <c>atc-dsc apply &lt;profiles&gt;</c> — downloads and applies one or more DSC profiles
/// to configure the system. Supports <c>--all</c>, <c>--file</c>,
/// <c>--yes</c> for non-interactive confirmation, and <c>--json</c> (with <c>--yes</c>),
/// which writes only the results as a JSON document.
/// </summary>
/// <param name="repository">The repository that provides the DSC profiles.</param>
/// <param name="dscClient">The client that runs DSC operations with the DSC v3 CLI.</param>
/// <param name="envInfo">The environment captured at startup: administrator rights, the DSC v3 CLI and WinGet.</param>
/// <param name="jsonOptions">The options for the <c>--json</c> output.</param>
/// <param name="console">The console to write to.</param>
public sealed class ApplyCommand(
    IProfileRepository repository,
    IDscClient dscClient,
    EnvironmentInfo envInfo,
    JsonSerializerOptions jsonOptions,
    IAnsiConsole console)
    : AsyncCommand<ApplyCommandSettings>
{
    /// <inheritdoc />
    public override async Task<int> ExecuteAsync(
        Spectre.Console.Cli.CommandContext context,
        ApplyCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await ConsoleHelper.WriteHeaderAsync(settings.Json, cancellationToken);

        if (!envInfo.IsAdmin)
        {
            RenderAdminWarning();
            return ConsoleExitStatusCodes.Failure;
        }

        List<(string Name, string Path)> filesToApply;

        try
        {
            filesToApply = await ResolveFilesAsync(settings, cancellationToken);
        }
        catch (Exception ex) when (ex is FileNotFoundException or HttpRequestException)
        {
            console.MarkupLine($"[red]Error:[/] {ex.Message.EscapeMarkup()}");
            return ConsoleExitStatusCodes.Failure;
        }

        if (filesToApply.Count == 0)
        {
            if (settings.Json)
            {
                await console.WriteJsonAsync(Array.Empty<ExecutionResult>(), jsonOptions, cancellationToken);
            }
            else
            {
                console.MarkupLine("[yellow]No profiles to apply.[/]");
            }

            return ConsoleExitStatusCodes.Success;
        }

        if (!settings.Yes &&
            !await ConfirmApplyAsync(filesToApply, cancellationToken))
        {
            return ConsoleExitStatusCodes.Success;
        }

        var (results, hasFailure) = await ApplyProfilesAsync(
            filesToApply,
            settings.Continue,
            settings.Json,
            cancellationToken);

        if (settings.Json)
        {
            await console.WriteJsonAsync(results, jsonOptions, cancellationToken);
        }
        else
        {
            RenderSummary(results);
        }

        return hasFailure ? ConsoleExitStatusCodes.Failure : ConsoleExitStatusCodes.Success;
    }

    private void RenderAdminWarning()
    {
        console.MarkupLine("[yellow bold]Apply requires administrator privileges.[/]");
        console.MarkupLine("[dim]Restart your terminal as administrator, or use 'atc-dsc test' instead.[/]");
    }

    private Task<bool> ConfirmApplyAsync(
        List<(string Name, string Path)> filesToApply,
        CancellationToken cancellationToken)
    {
        console.MarkupLine("[bold]The following profiles will be applied:[/]");

        foreach (var (name, _) in filesToApply)
        {
            console.MarkupLine($"  - {name.EscapeMarkup()}");
        }

        console.WriteLine();

        return console.ConfirmAsync("Proceed?", cancellationToken: cancellationToken);
    }

    private async Task<(List<ExecutionResult> Results, bool HasFailure)> ApplyProfilesAsync(
        List<(string Name, string Path)> filesToApply,
        bool continueOnFailure,
        bool json,
        CancellationToken cancellationToken)
    {
        var results = new List<ExecutionResult>();
        var hasFailure = false;

        foreach (var (name, path) in filesToApply)
        {
            // With --json, nothing but the JSON document is written: no spinner and no result lines.
            var result = json
                ? await dscClient.ApplyAsync(path, cancellationToken)
                : await console
                    .Status()
                    .Spinner(Spinner.Known.Dots)
                    .StartAsync(
                        $"Applying {name}...",
                        _ => dscClient.ApplyAsync(path, cancellationToken));

            results.Add(result);

            if (!json)
            {
                RenderResult(result);
            }

            if (result.Success)
            {
                continue;
            }

            hasFailure = true;

            if (!continueOnFailure)
            {
                break;
            }
        }

        return (results, hasFailure);
    }

    private void RenderResult(ExecutionResult result)
    {
        var statusIcon = result.Success ? "[green]PASS[/]" : "[red]FAIL[/]";
        console.MarkupLine($"  {statusIcon} {result.ProfileName.EscapeMarkup()} [dim]({result.Duration.TotalSeconds:F1}s)[/]");

        foreach (var res in result.Results.Where(r => r.State == ResourceState.Failed))
        {
            console.MarkupLine($"    [red]\u2717 {res.Name.EscapeMarkup()}[/]");

            if (res.ErrorMessage is not null)
            {
                console.MarkupLine($"      {res.ErrorMessage.EscapeMarkup()}");
            }
        }
    }

    private void RenderSummary(List<ExecutionResult> results)
    {
        console.WriteLine();

        var total = results.Count;
        var passed = results.Count(r => r.Success);
        var failed = total - passed;

        console.MarkupLine($"  [bold]Results:[/] {passed} passed, {failed} failed, {total} total");
    }

    private async Task<List<(string Name, string Path)>> ResolveFilesAsync(
        ApplyCommandSettings settings,
        CancellationToken cancellationToken)
    {
        if (settings.File is not null)
        {
            var fullPath = Path.GetFullPath(settings.File);

            return File.Exists(fullPath)
                ? [(Path.GetFileNameWithoutExtension(fullPath), fullPath)]
                : throw new FileNotFoundException($"File not found: {settings.File}", fullPath);
        }

        var profileNames = settings.Profiles ?? [];

        if (settings.All)
        {
            var allProfiles = await repository.ListProfilesAsync(cancellationToken);
            profileNames = allProfiles
                .Select(p => p.FileName)
                .ToArray();
        }

        var files = new List<(string, string)>();

        foreach (var profile in profileNames)
        {
            var fileName = ProfileFileNameExtensions.ResolveFileName(profile);
            var tempPath = await repository.DownloadToTempAsync(fileName, cancellationToken);
            files.Add((profile, tempPath));
        }

        return files;
    }
}