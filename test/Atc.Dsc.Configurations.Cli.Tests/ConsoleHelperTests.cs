namespace Atc.Dsc.Configurations.Cli.Tests;

/// <summary>
/// When the start-up banner and the update check are written, and what the update notice says.
/// </summary>
public sealed class ConsoleHelperTests
{
    private static readonly Version CurrentVersion = new(1, 6, 0, 0);

    [Fact]
    public void ShouldWriteHeader_Terminal_ReturnsTrue()
    {
        // Act
        var result = ConsoleHelper.ShouldWriteHeader(isOutputRedirected: false, machineReadableOutput: false);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ShouldWriteHeader_RedirectedOrMachineReadableOutput_ReturnsFalse(
        bool isOutputRedirected,
        bool machineReadableOutput)
    {
        // Act
        var result = ConsoleHelper.ShouldWriteHeader(isOutputRedirected, machineReadableOutput);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("ATC_DSC_NO_UPDATE_CHECK", "0")]
    [InlineData("ATC_DSC_NO_UPDATE_CHECK", "false")]
    [InlineData("CI", "false")]
    public void ShouldCheckForUpdates_NotTurnedOff_ReturnsTrue(
        string? variable,
        string? value)
    {
        // Act
        var result = ConsoleHelper.ShouldCheckForUpdates(
            suppressed: false,
            name => name == variable ? value : null,
            CurrentVersion);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void ShouldCheckForUpdates_NoUpdateCheckOption_ReturnsFalse()
    {
        // Act
        var result = ConsoleHelper.ShouldCheckForUpdates(
            suppressed: true,
            _ => null,
            CurrentVersion);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData("ATC_DSC_NO_UPDATE_CHECK", "1")]
    [InlineData("ATC_DSC_NO_UPDATE_CHECK", "true")]
    [InlineData("ATC_DSC_NO_UPDATE_CHECK", "TRUE")]
    [InlineData("CI", "1")]
    [InlineData("CI", "true")]
    public void ShouldCheckForUpdates_TurnedOffByEnvironment_ReturnsFalse(
        string variable,
        string value)
    {
        // Act
        var result = ConsoleHelper.ShouldCheckForUpdates(
            suppressed: false,
            name => name == variable ? value : null,
            CurrentVersion);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void ShouldCheckForUpdates_DevelopmentBuild_ReturnsFalse()
    {
        // Act
        var result = ConsoleHelper.ShouldCheckForUpdates(
            suppressed: false,
            _ => null,
            new Version(1, 0, 0, 0));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task WriteUpdateNoticeAsync_NewerVersionOnFeed_WritesTheUpdateCommand()
    {
        // Arrange
        using var console = new TestConsole();
        var nugetFeedClient = Substitute.For<INugetFeedClient>();
        nugetFeedClient
            .GetLatestStableVersionAsync("atc-dsc", Arg.Any<CancellationToken>())
            .Returns(new Version(1, 7, 0));

        // Act
        var written = await ConsoleHelper.WriteUpdateNoticeAsync(
            console,
            nugetFeedClient,
            CurrentVersion,
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(written);
        Assert.Contains("Update available", console.Output, StringComparison.Ordinal);
        Assert.Contains("1.7.0", console.Output, StringComparison.Ordinal);
        Assert.Contains("dotnet tool update -g atc-dsc", console.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1.6.0")]
    [InlineData("1.5.2")]
    [InlineData(null)]
    public async Task WriteUpdateNoticeAsync_NoNewerVersionOnFeed_WritesNothing(
        string? latestVersion)
    {
        // Arrange
        using var console = new TestConsole();
        var nugetFeedClient = Substitute.For<INugetFeedClient>();
        nugetFeedClient
            .GetLatestStableVersionAsync("atc-dsc", Arg.Any<CancellationToken>())
            .Returns(latestVersion is null ? null : Version.Parse(latestVersion));

        // Act
        var written = await ConsoleHelper.WriteUpdateNoticeAsync(
            console,
            nugetFeedClient,
            CurrentVersion,
            TestContext.Current.CancellationToken);

        // Assert
        Assert.False(written);
        Assert.Empty(console.Output);
    }

    [Fact]
    public async Task WriteUpdateNoticeAsync_FeedThrows_WritesNothing()
    {
        // Arrange
        using var console = new TestConsole();
        var nugetFeedClient = Substitute.For<INugetFeedClient>();
        nugetFeedClient
            .GetLatestStableVersionAsync("atc-dsc", Arg.Any<CancellationToken>())
            .Returns<Version?>(_ => throw new HttpRequestException("No network"));

        // Act
        var written = await ConsoleHelper.WriteUpdateNoticeAsync(
            console,
            nugetFeedClient,
            CurrentVersion,
            TestContext.Current.CancellationToken);

        // Assert
        Assert.False(written);
        Assert.Empty(console.Output);
    }
}