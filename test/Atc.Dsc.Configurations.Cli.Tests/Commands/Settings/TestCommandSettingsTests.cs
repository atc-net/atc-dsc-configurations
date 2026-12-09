namespace Atc.Dsc.Configurations.Cli.Tests.Commands.Settings;

public sealed class TestCommandSettingsTests
{
    [Fact]
    public void Validate_Profiles_IsSuccessful()
    {
        // Arrange
        var settings = new TestCommandSettings { Profiles = ["dotnet", "azure"] };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.True(result.Successful);
    }

    [Fact]
    public void Validate_NoProfiles_AsksForAProfile()
    {
        // Arrange
        var settings = new TestCommandSettings { Profiles = [] };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.False(result.Successful);
        Assert.Equal("Specify at least one profile to test.", result.Message);
    }
}