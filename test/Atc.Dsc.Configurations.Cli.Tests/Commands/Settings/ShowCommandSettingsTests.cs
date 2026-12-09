namespace Atc.Dsc.Configurations.Cli.Tests.Commands.Settings;

public sealed class ShowCommandSettingsTests
{
    [Fact]
    public void Validate_Profile_IsSuccessful()
    {
        // Arrange
        var settings = new ShowCommandSettings { Profile = "dotnet" };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.True(result.Successful);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Validate_EmptyProfile_SaysTheProfileIsRequired(string profile)
    {
        // Arrange
        var settings = new ShowCommandSettings { Profile = profile };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.False(result.Successful);
        Assert.Equal("Profile name is required.", result.Message);
    }
}