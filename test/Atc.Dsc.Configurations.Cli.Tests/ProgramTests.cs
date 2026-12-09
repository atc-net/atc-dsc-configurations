namespace Atc.Dsc.Configurations.Cli.Tests;

public sealed class ProgramTests
{
    [Theory]
    [InlineData("--json requires --yes.", "apply", "dotnet", "--json")]
    [InlineData("Unknown option 'bogus'", "list", "--bogus")]
    [InlineData("Unknown command 'bogus'", "bogus")]
    [InlineData("missing required argument 'profile'", "show")]
    public async Task RunAsync_InvalidArguments_ExitsWithOne(
        string expectedError,
        params string[] args)
    {
        // Arrange
        using var console = new TestConsole();
        var app = CreateApp(console);

        // Act
        var exitCode = await app.RunAsync(args, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains(expectedError, console.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_Version_ExitsWithZero()
    {
        // Arrange
        using var console = new TestConsole();
        var app = CreateApp(console);

        // Act
        var exitCode = await app.RunAsync(["--version"], TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
    }

    private static CommandApp<InteractiveCommand> CreateApp(TestConsole console)
    {
        var app = CommandAppFactory.CreateWithRootCommand<InteractiveCommand>(new ServiceCollection());
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));
        return app;
    }
}