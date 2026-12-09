namespace Atc.Dsc.Configurations.Cli.Tests.Extensions;

public sealed class CommandAppExtensionsTests
{
    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public async Task ConfigureCommands_VersionOption_WritesTheVersionWithoutRunningTheInteractiveCommand(
        string option)
    {
        // Arrange
        using var console = new TestConsole();
        var app = new CommandApp<InteractiveCommand>();
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        // Act
        var exitCode = await app.RunAsync([option], TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Equal(Program.GetDisplayVersion(), console.Output.Trim());
    }
}