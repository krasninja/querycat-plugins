using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace QueryCat.Plugins.Github;

/// <summary>
/// Extensions to read values from <see cref="JsonNode" /> by path like "user.login".
/// All methods return null if the path does not exist.
/// </summary>
internal static class JsonNodeExtensions
{
    /// <summary>
    /// Get string value.
    /// </summary>
    /// <param name="node">JSON node.</param>
    /// <param name="path">Path to the property.</param>
    /// <returns>String or null.</returns>
    public static string? GetString(this JsonNode node, string path) => GetValue(node, path)?.ToString();

    /// <summary>
    /// Get integer value.
    /// </summary>
    /// <param name="node">JSON node.</param>
    /// <param name="path">Path to the property.</param>
    /// <returns>Integer or null.</returns>
    public static long? GetInteger(this JsonNode node, string path) => GetValue(node, path)?.GetValue<long>();

    /// <summary>
    /// Get boolean value.
    /// </summary>
    /// <param name="node">JSON node.</param>
    /// <param name="path">Path to the property.</param>
    /// <returns>Boolean or null.</returns>
    public static bool? GetBoolean(this JsonNode node, string path) => GetValue(node, path)?.GetValue<bool>();

    /// <summary>
    /// Get UTC date and time value.
    /// </summary>
    /// <param name="node">JSON node.</param>
    /// <param name="path">Path to the property.</param>
    /// <returns>Date and time or null.</returns>
    public static DateTime? GetTimestamp(this JsonNode node, string path)
        => GetValue(node, path)?.GetValue<DateTimeOffset>().UtcDateTime;

    /// <summary>
    /// Get the name of the enumeration value. GitHub uses snake case ("has_hooks"),
    /// the columns use pascal case ("HasHooks").
    /// </summary>
    /// <param name="node">JSON node.</param>
    /// <param name="path">Path to the property.</param>
    /// <returns>Name or null.</returns>
    public static string? GetEnumName(this JsonNode node, string path)
    {
        var value = GetString(node, path);
        return value switch
        {
            null => null,
            "rubygems" => "RubyGems",
            _ => string.Concat(value
                .Split('_', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => char.ToUpper(p[0], CultureInfo.InvariantCulture) + p[1..])),
        };
    }

    /// <summary>
    /// Get array items without nulls.
    /// </summary>
    /// <param name="node">JSON array.</param>
    /// <returns>Items.</returns>
    public static IEnumerable<JsonNode> GetItems(this JsonNode? node)
        => node is JsonArray array ? array.OfType<JsonNode>() : [];

    private static JsonValue? GetValue(JsonNode node, string path)
    {
        JsonNode? currentNode = node;
        foreach (var part in path.Split('.'))
        {
            currentNode = (currentNode as JsonObject)?[part];
        }
        return currentNode is JsonValue value && value.GetValueKind() != JsonValueKind.Null ? value : null;
    }
}
