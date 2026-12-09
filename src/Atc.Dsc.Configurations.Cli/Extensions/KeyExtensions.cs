namespace Atc.Dsc.Configurations.Cli.Extensions;

/// <summary>
/// Reads which character a <see cref="Key"/> types.
/// </summary>
internal static class KeyExtensions
{
    /// <summary>
    /// Tells whether the key types the character. A terminal that uses the kitty keyboard protocol, such as Windows
    /// Terminal, reports a character typed with Shift (<c>?</c>, or <c>/</c> on a Danish keyboard) with the Shift
    /// flag set, so the flag is ignored.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    /// <param name="character">The character to look for.</param>
    /// <returns><see langword="true"/> when the key types <paramref name="character"/>.</returns>
    public static bool IsCharacter(
        this Key key,
        char character)
    {
        ArgumentNullException.ThrowIfNull(key);

        return key.NoShift == character;
    }
}