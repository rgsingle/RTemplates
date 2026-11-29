using System.Text.Json;

internal static class JsonContextLoader
{
    public static Dictionary<string, object?> Load(string? dataFile)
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

        return context;
    }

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
