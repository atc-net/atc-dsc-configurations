namespace Atc.Dsc.Configurations.Cli.Tests.Commands;

public sealed class TestCommandTests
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
        var longErrorMessage = "The package is not installed: " + new string('x', 100);
        var dscClient = Substitute.For<IDscClient>();
        dscClient
            .TestAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ExecutionResult(
                "dotnet",
                ExecutionMode.Test,
                Success: false,
                [new ResourceResult("Install DotNet SDK 10", "Microsoft.WinGet/Package", ResourceState.NonCompliant, longErrorMessage)],
                TimeSpan.FromSeconds(2)));
        using var console = new TestConsole();
        var command = new TestCommand(Substitute.For<IProfileRepository>(), dscClient, JsonOptions, console);
        var settings = new TestCommandSettings { Profiles = ["dotnet"], Json = true };

        // Act
        var exitCode = await command.ExecuteAsync(CreateContext(), settings, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(console.Output);
        Assert.Equal(1, document.RootElement.GetArrayLength());
        Assert.Equal(
            longErrorMessage,
            document.RootElement[0].GetProperty("results")[0].GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task ExecuteAsync_WithoutJson_WritesTheResultsAndTheSummary()
    {
        // Arrange
        var dscClient = Substitute.For<IDscClient>();
        dscClient
            .TestAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ExecutionResult("dotnet", ExecutionMode.Test, Success: true, [], TimeSpan.FromSeconds(2)));
        using var console = new TestConsole();
        var command = new TestCommand(Substitute.For<IProfileRepository>(), dscClient, JsonOptions, console);
        var settings = new TestCommandSettings { Profiles = ["dotnet"] };

        // Act
        var exitCode = await command.ExecuteAsync(CreateContext(), settings, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("PASS dotnet", console.Output, StringComparison.Ordinal);
        Assert.Contains("Results: 1 passed, 0 failed, 1 total", console.Output, StringComparison.Ordinal);
    }

    private static CommandContext CreateContext()
        => new([], Substitute.For<IRemainingArguments>(), "test", data: null);
}