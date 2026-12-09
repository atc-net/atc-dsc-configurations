namespace Atc.Dsc.Configurations.Cli.Tests.Commands;

public sealed class ListCommandTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    [Fact]
    public async Task ExecuteAsync_Json_WritesOnlyTheJsonDocument()
    {
        // Arrange
        var longDescription = "Install tools for .NET development: " + new string('x', 100);
        var repository = Substitute.For<IProfileRepository>();
        repository
            .ListProfilesAsync(Arg.Any<CancellationToken>())
            .Returns(
            [
                new ProfileSummary("dotnet-configuration.dsc.yaml", "dotnet configuration", longDescription),
                new ProfileSummary("os-configuration.dsc.yaml", "os configuration", Description: null),
            ]);
        using var console = new TestConsole();
        var command = new ListCommand(repository, Substitute.For<IProfileParser>(), JsonOptions, console);
        var settings = new ListCommandSettings { Json = true };

        // Act
        var exitCode = await command.ExecuteAsync(
            new CommandContext([], Substitute.For<IRemainingArguments>(), "list", data: null),
            settings,
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.Output);
        Assert.Equal(2, document.RootElement.GetArrayLength());
        Assert.Equal(longDescription, document.RootElement[0].GetProperty("description").GetString());
    }
}