namespace Atc.Dsc.Configurations.Cli.Tests.Commands;

public sealed class ApplyCommandTests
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
        var longErrorMessage = "The package could not be installed: " + new string('x', 100);
        var dscClient = Substitute.For<IDscClient>();
        dscClient
            .ApplyAsync(Arg.Is<string>(path => path.EndsWith("dotnet-configuration.dsc.yaml", StringComparison.Ordinal)), Arg.Any<CancellationToken>())
            .Returns(new ExecutionResult("dotnet", ExecutionMode.Apply, Success: true, [], TimeSpan.FromSeconds(3)));
        dscClient
            .ApplyAsync(Arg.Is<string>(path => path.EndsWith("azure-configuration.dsc.yaml", StringComparison.Ordinal)), Arg.Any<CancellationToken>())
            .Returns(new ExecutionResult(
                "azure",
                ExecutionMode.Apply,
                Success: false,
                [new ResourceResult("Install Azure CLI", "Microsoft.WinGet/Package", ResourceState.Failed, longErrorMessage)],
                TimeSpan.FromSeconds(2)));
        using var console = new TestConsole();
        var command = CreateCommand(Substitute.For<IProfileRepository>(), dscClient, console);
        var settings = new ApplyCommandSettings { Profiles = ["dotnet", "azure"], Json = true, Yes = true, Continue = true };

        // Act
        var exitCode = await command.ExecuteAsync(CreateContext(), settings, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(console.Output);
        Assert.Equal(2, document.RootElement.GetArrayLength());
        Assert.Equal("dotnet", document.RootElement[0].GetProperty("profileName").GetString());
        Assert.Equal(
            longErrorMessage,
            document.RootElement[1].GetProperty("results")[0].GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task ExecuteAsync_JsonWithoutProfilesToApply_WritesAnEmptyArray()
    {
        // Arrange
        var repository = Substitute.For<IProfileRepository>();
        repository
            .ListProfilesAsync(Arg.Any<CancellationToken>())
            .Returns([]);
        using var console = new TestConsole();
        var command = CreateCommand(repository, Substitute.For<IDscClient>(), console);
        var settings = new ApplyCommandSettings { All = true, Json = true, Yes = true };

        // Act
        var exitCode = await command.ExecuteAsync(CreateContext(), settings, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.Output);
        Assert.Equal(0, document.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExecuteAsync_WithoutJson_WritesTheResultsAndTheSummary()
    {
        // Arrange
        var dscClient = Substitute.For<IDscClient>();
        dscClient
            .ApplyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ExecutionResult("dotnet", ExecutionMode.Apply, Success: true, [], TimeSpan.FromSeconds(3)));
        using var console = new TestConsole();
        var command = CreateCommand(Substitute.For<IProfileRepository>(), dscClient, console);
        var settings = new ApplyCommandSettings { Profiles = ["dotnet"], Yes = true };

        // Act
        var exitCode = await command.ExecuteAsync(CreateContext(), settings, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("PASS dotnet", console.Output, StringComparison.Ordinal);
        Assert.Contains("Results: 1 passed, 0 failed, 1 total", console.Output, StringComparison.Ordinal);
    }

    private static ApplyCommand CreateCommand(
        IProfileRepository repository,
        IDscClient dscClient,
        TestConsole console)
        => new(
            repository,
            dscClient,
            new EnvironmentInfo(IsAdmin: true, DscCliAvailable: true, "3.2.2", WinGetAvailable: true, "1.9.0"),
            JsonOptions,
            console);

    private static CommandContext CreateContext()
        => new([], Substitute.For<IRemainingArguments>(), "apply", data: null);
}