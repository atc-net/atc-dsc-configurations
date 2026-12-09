namespace Atc.Dsc.Configurations.Cli.Extensions;

/// <summary>
/// Writes the output of the <c>--json</c> option.
/// </summary>
internal static class JsonOutputExtensions
{
    /// <summary>
    /// Writes a value as a JSON document straight to the console's output: not wrapped at the console width,
    /// which would break long string values, and not read as markup.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="console">The console the JSON is written to.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="jsonOptions">The options the value is serialized with.</param>
    /// <param name="cancellationToken">A token that cancels the write.</param>
    /// <returns>A task that completes once the JSON has been written.</returns>
    internal static Task WriteJsonAsync<T>(
        this IAnsiConsole console,
        T value,
        JsonSerializerOptions jsonOptions,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(console);

        var json = JsonSerializer.Serialize(value, jsonOptions);
        return console.Profile.Out.Writer.WriteLineAsync(json.AsMemory(), cancellationToken);
    }
}