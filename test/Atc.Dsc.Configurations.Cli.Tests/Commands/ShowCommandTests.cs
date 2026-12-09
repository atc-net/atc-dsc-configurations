namespace Atc.Dsc.Configurations.Cli.Tests.Commands;

public sealed class ShowCommandTests
{
    [Fact]
    public async Task ExecuteAsync_Raw_WritesTheYamlUnchanged()
    {
        // Arrange
        var content =
            "# yaml-language-server: $schema=https://aka.ms/dsc/schemas/v3/bundled/config/document.vscode.json\n" +
            "resources:\n" +
            "  - name: [red]Not markup[/]\n" +
            "    description: " + new string('x', 100) + "\n";
        var repository = Substitute.For<IProfileRepository>();
        repository
            .GetProfileContentAsync("dotnet-configuration.dsc.yaml", Arg.Any<CancellationToken>())
            .Returns(content);
        using var console = new TestConsole();
        var command = new ShowCommand(repository, Substitute.For<IProfileParser>(), console);
        var settings = new ShowCommandSettings { Profile = "dotnet", Raw = true };

        // Act
        var exitCode = await command.ExecuteAsync(
            new CommandContext([], Substitute.For<IRemainingArguments>(), "show", data: null),
            settings,
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Equal(content, console.Output);
    }
}