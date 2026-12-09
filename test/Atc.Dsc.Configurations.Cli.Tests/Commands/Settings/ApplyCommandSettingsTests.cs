namespace Atc.Dsc.Configurations.Cli.Tests.Commands.Settings;

public sealed class ApplyCommandSettingsTests
{
    [Fact]
    public void Validate_Profiles_IsSuccessful()
    {
        // Arrange
        var settings = new ApplyCommandSettings { Profiles = ["dotnet"] };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.True(result.Successful);
    }

    [Fact]
    public void Validate_All_IsSuccessful()
    {
        // Arrange
        var settings = new ApplyCommandSettings { All = true };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.True(result.Successful);
    }

    [Fact]
    public void Validate_File_IsSuccessful()
    {
        // Arrange
        var settings = new ApplyCommandSettings { File = "my-config.dsc.yaml" };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.True(result.Successful);
    }

    [Fact]
    public void Validate_NoProfilesAllOrFile_NamesTheOptionsAsTyped()
    {
        // Arrange
        var settings = new ApplyCommandSettings { Profiles = [] };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.False(result.Successful);
        Assert.Equal("Specify profile(s), --all, or --file.", result.Message);
    }

    [Fact]
    public void Validate_JsonWithoutYes_SaysJsonRequiresYes()
    {
        // Arrange
        var settings = new ApplyCommandSettings { Profiles = ["dotnet"], Json = true };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.False(result.Successful);
        Assert.Equal("--json requires --yes.", result.Message);
    }

    [Fact]
    public void Validate_JsonWithYes_IsSuccessful()
    {
        // Arrange
        var settings = new ApplyCommandSettings { Profiles = ["dotnet"], Json = true, Yes = true };

        // Act
        var result = settings.Validate();

        // Assert
        Assert.True(result.Successful);
    }
}