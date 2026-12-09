namespace Atc.Dsc.Configurations.Cli.Tests.Extensions;

public sealed class KeyExtensionsTests
{
    [Theory]
    [InlineData('?')]
    [InlineData('/')]
    [InlineData('[')]
    [InlineData(']')]
    public void IsCharacter_TheCharacter_IsTrue(char character)
    {
        // Arrange
        var key = new Terminal.Gui.Input.Key(character);

        // Act
        var result = key.IsCharacter(character);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData('?')]
    [InlineData('/')]
    public void IsCharacter_TheCharacterWithTheShiftFlag_IsTrue(char character)
    {
        // Arrange
        var key = new Terminal.Gui.Input.Key(character).WithShift;

        // Act
        var result = key.IsCharacter(character);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData('+')]
    [InlineData('/')]
    public void IsCharacter_AnotherCharacter_IsFalse(char character)
    {
        // Arrange
        var key = new Terminal.Gui.Input.Key(character).WithShift;

        // Act
        var result = key.IsCharacter('?');

        // Assert
        Assert.False(result);
    }
}