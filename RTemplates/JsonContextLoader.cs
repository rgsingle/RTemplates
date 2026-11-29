using System.Text.Json;

/// <summary>
/// Loads JSON objects into expression contexts and applies supported manifest specialization values.
/// </summary>
internal static class JsonContextLoader
{
    /// <summary>
    /// Loads a top-level JSON object and optionally replaces top-level values with manifest parameters.
    /// </summary>
    public static Dictionary<string, object?> Load(string? dataFile, JsonElement? parameters = null)
    {
        var context = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (dataFile == null)
            return context;

        var fullPath = Path.GetFullPath(dataFile);
        using var document = JsonDocument.Parse(File.ReadAllText(fullPath));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new JsonException($"JSON data file '{dataFile}' must contain a top-level object.");

        foreach (var property in document.RootElement.EnumerateObject())
            context[property.Name] = ConvertJsonValue(property.Value);

        if (parameters.HasValue)
            ApplyParameters(context, parameters.Value);

        return context;
    }

    /// <summary>
    /// Applies a manifest parameters object as a shallow, deterministic context overlay.
    /// </summary>
    internal static void ApplyParameters(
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
    internal static object? ConvertJsonValue(JsonElement value)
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
