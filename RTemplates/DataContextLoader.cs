using System.Text.Json;

/// <summary>
/// Loads supported data files into expression contexts and applies manifest parameter overlays.
/// </summary>
internal static class DataContextLoader
{
    /// <summary>
    /// Loads a top-level JSON or YAML mapping and optionally overlays manifest parameters.
    /// </summary>
    public static Dictionary<string, object?> Load(string? dataFile, JsonElement? parameters = null)
    {
        var context = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (dataFile == null)
            return context;

        var fullPath = Path.GetFullPath(dataFile);
        var extension = Path.GetExtension(fullPath);
        if (string.Equals(extension, ".yaml", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(extension, ".yml", StringComparison.OrdinalIgnoreCase))
        {
            context = YamlContextDeserializer.Load(fullPath);
        }
        else if (string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            context = LoadJson(fullPath, dataFile);
        }
        else
        {
            throw new NotSupportedException(
                $"Data file '{dataFile}' has an unsupported extension. Use '.json', '.yaml', or '.yml'.");
        }

        if (parameters.HasValue)
            ApplyParameters(context, parameters.Value);

        return context;
    }

    /// <summary>
    /// Loads JSON values into the CLR shapes understood by the template expression engine.
    /// </summary>
    private static Dictionary<string, object?> LoadJson(string fullPath, string dataFile)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(fullPath));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new JsonException($"JSON data file '{dataFile}' must contain a top-level object.");

        var context = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
            context[property.Name] = ConvertJsonValue(property.Value);
        return context;
    }

    /// <summary>
    /// Applies a manifest parameters object as a shallow, deterministic context overlay.
    /// </summary>
    private static void ApplyParameters(
        IDictionary<string, object?> context,
        JsonElement parameters)
    {
        if (parameters.ValueKind != JsonValueKind.Object)
            throw new JsonException("Manifest property 'parameters' must be a JSON object.");

        foreach (var property in parameters.EnumerateObject())
            context[property.Name] = ConvertJsonValue(property.Value);
    }

    /// <summary>
    /// Converts JSON values into the CLR shapes understood by the template expression engine.
    /// </summary>
    private static object? ConvertJsonValue(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Object => value.EnumerateObject().ToDictionary(
                property => property.Name,
                property => ConvertJsonValue(property.Value),
                StringComparer.Ordinal),
            JsonValueKind.Array => value.EnumerateArray().Select(ConvertJsonValue).ToArray(),
            JsonValueKind.String => value.GetString()!,
            JsonValueKind.Number when value.TryGetInt32(out var integer) => integer,
            JsonValueKind.Number when value.TryGetInt64(out var longInteger) => longInteger,
            JsonValueKind.Number when value.TryGetDecimal(out var decimalNumber) => decimalNumber,
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => throw new JsonException($"Unsupported JSON value '{value.ValueKind}'.")
        };
    }
}
