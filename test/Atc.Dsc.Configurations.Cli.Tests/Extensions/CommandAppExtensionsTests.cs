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

    [Theory]
    [InlineData("list", "--bogus")]
    [InlineData("list", "--json", "--bogus")]
    [InlineData("show", "dotnet", "--bogus")]
    [InlineData("test", "dotnet", "--bogus")]
    [InlineData("update", "--bogus")]
    public async Task ConfigureCommands_UnknownOption_IsRefused(
        params string[] args)
    {
        // Act
        var exception = await Record.ExceptionAsync(() => RunWithoutServicesAsync(args));

        // Assert
        var parseException = Assert.IsType<CommandParseException>(exception);
        Assert.Contains("bogus", parseException.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("list")]
    [InlineData("list", "--verbose")]
    [InlineData("list", "--json", "--verbose")]
    [InlineData("show", "dotnet")]
    [InlineData("show", "dotnet", "--raw")]
    [InlineData("test", "os", "dotnet", "azure")]
    [InlineData("test", "os", "--json", "--verbose")]
    [InlineData("test", "dotnet", "azure", "--continue")]
    [InlineData("apply", "os", "dotnet", "azure")]
    [InlineData("apply", "--all", "--yes")]
    [InlineData("apply", "--file", "./custom.dsc.yaml")]
    [InlineData("apply", "dotnet", "azure", "--continue")]
    [InlineData("update")]
    public async Task ConfigureCommands_DocumentedExamples_AreParsed(
        params string[] args)
    {
        // Act
        var exception = await Record.ExceptionAsync(() => RunWithoutServicesAsync(args));

        // Assert: the app has no services, so the command can't be created and nothing runs,
        // but the command line got past the parser.
        Assert.NotNull(exception);
        Assert.IsNotType<CommandParseException>(exception);
    }

    private static async Task RunWithoutServicesAsync(string[] args)
    {
        var app = new CommandApp<InteractiveCommand>();
        app.ConfigureCommands();
        app.Configure(config => config.PropagateExceptions());

        _ = await app.RunAsync(args, TestContext.Current.CancellationToken);
    }
}