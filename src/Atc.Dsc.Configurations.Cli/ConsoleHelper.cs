namespace Atc.Dsc.Configurations.Cli;

/// <summary>
/// Renders the CLI startup banner (Braille logo + ATC block + info rows)
/// and tells the user when nuget.org has a newer version of the tool.
/// </summary>
public static class ConsoleHelper
{
    private static bool updateCheckSuppressed;

    /// <summary>
    /// Prints the ATC DSC startup banner and, when nuget.org has a newer version, an "Update available" notice
    /// with the <c>dotnet tool update -g atc-dsc</c> command. Nothing is written when the output is redirected
    /// or when the command writes output that a program reads.
    /// </summary>
    /// <param name="machineReadableOutput">Whether the command writes output that a program reads (<c>--json</c> or <c>--raw</c>).</param>
    /// <param name="cancellationToken">A token that cancels the update check.</param>
    /// <returns>A task that completes once the banner and the notice, if any, have been written.</returns>
    public static async Task WriteHeaderAsync(
        bool machineReadableOutput,
        CancellationToken cancellationToken)
    {
        if (!ShouldWriteHeader(System.Console.IsOutputRedirected, machineReadableOutput))
        {
            return;
        }

        System.Console.OutputEncoding = Encoding.UTF8;

        StartupBanner.Print(Program.GetDisplayVersion());

        var currentVersion = CliHelper.GetCurrentVersion();
        if (!ShouldCheckForUpdates(updateCheckSuppressed, Environment.GetEnvironmentVariable, currentVersion))
        {
            return;
        }

        await WriteUpdateNoticeAsync(
            AnsiConsole.Console,
            new NugetFeedClient(),
            currentVersion,
            cancellationToken);
    }

    /// <summary>
    /// Turns the update check off for the rest of this process, for the <c>--no-update-check</c> option.
    /// </summary>
    public static void SuppressUpdateCheck()
        => updateCheckSuppressed = true;

    /// <summary>
    /// Tells whether the banner and the update check are written: only to a terminal, and not for a command
    /// that writes output that a program reads.
    /// </summary>
    /// <param name="isOutputRedirected">Whether the standard output is redirected.</param>
    /// <param name="machineReadableOutput">Whether the command writes output that a program reads.</param>
    /// <returns><see langword="true"/> when the banner and the update check are written; otherwise <see langword="false"/>.</returns>
    internal static bool ShouldWriteHeader(
        bool isOutputRedirected,
        bool machineReadableOutput)
        => !isOutputRedirected &&
           !machineReadableOutput;

    /// <summary>
    /// Tells whether nuget.org is asked for a newer version: not after <c>--no-update-check</c>, not in CI
    /// (<c>CI</c> is <c>1</c> or <c>true</c>), not when <c>ATC_DSC_NO_UPDATE_CHECK</c> is <c>1</c> or <c>true</c>,
    /// and not for a development build.
    /// </summary>
    /// <param name="suppressed">Whether <c>--no-update-check</c> was given.</param>
    /// <param name="getEnvironmentVariable">Reads an environment variable by name.</param>
    /// <param name="currentVersion">The version of the running tool.</param>
    /// <returns><see langword="true"/> when the update check runs; otherwise <see langword="false"/>.</returns>
    internal static bool ShouldCheckForUpdates(
        bool suppressed,
        Func<string, string?> getEnvironmentVariable,
        Version currentVersion)
        => !suppressed &&
           !CliUpdateCheckHelper.IsUpdateCheckDisabled(getEnvironmentVariable, Program.NoUpdateCheckVariable) &&
           !CliUpdateCheckHelper.IsDevelopmentVersion(currentVersion);

    /// <summary>
    /// Asks the feed for a newer stable version, within the 2 second budget, and writes the "Update available"
    /// notice when there is one. Never throws when the feed cannot be reached.
    /// </summary>
    /// <param name="console">The console the notice is written to.</param>
    /// <param name="nugetFeedClient">The client the latest version is looked up with.</param>
    /// <param name="currentVersion">The version of the running tool.</param>
    /// <param name="cancellationToken">A token that cancels the lookup.</param>
    /// <returns><see langword="true"/> when the notice was written; otherwise <see langword="false"/>.</returns>
    internal static async Task<bool> WriteUpdateNoticeAsync(
        IAnsiConsole console,
        INugetFeedClient nugetFeedClient,
        Version currentVersion,
        CancellationToken cancellationToken)
    {
        var latestVersion = await CliUpdateCheckHelper.TryGetNewerVersionAsync(
            nugetFeedClient,
            Program.PackageId,
            currentVersion,
            CliUpdateCheckHelper.DefaultBudget,
            cancellationToken);

        if (latestVersion is null)
        {
            return false;
        }

        CliUpdateCheckHelper.WriteUpdateAvailable(console, Program.PackageId, currentVersion, latestVersion);
        return true;
    }
}