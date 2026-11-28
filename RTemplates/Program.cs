using System.Text.Json;
using RTemplates.Core;

try
{
    return Run(args);
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    return 1;
}

static int Run(string[] arguments)
{
    if (arguments.Length == 0 || arguments.Contains("--help", StringComparer.Ordinal) || arguments.Contains("-h", StringComparer.Ordinal))
    {
        PrintUsage();
        return arguments.Length == 0 ? 2 : 0;
    }

    var templateFileArgument = arguments[0];
    if (templateFileArgument.StartsWith("-", StringComparison.Ordinal))
        throw new ArgumentException("A template file must be the first argument.");

    var templatePath = Path.GetFullPath(templateFileArgument);
    if (Directory.Exists(templatePath))
        throw new ArgumentException($"'{templateFileArgument}' is a directory. Specify an individual template file.");
    if (!File.Exists(templatePath))
        throw new FileNotFoundException($"Template file '{templateFileArgument}' was not found.", templatePath);

    string? outputFileArgument = null;
    string? dataFileArgument = null;
    for (var index = 1; index < arguments.Length; index++)
    {
        switch (arguments[index])
        {
            case "--data":
                if (dataFileArgument != null)
                    throw new ArgumentException("--data can only be specified once.");
                if (++index >= arguments.Length)
                    throw new ArgumentException("--data requires a JSON file path.");
                dataFileArgument = arguments[index];
                break;
            case "--output":
                if (++index >= arguments.Length)
                    throw new ArgumentException("--output requires an output file path.");
                if (outputFileArgument != null)
                    throw new ArgumentException("--output can only be specified once.");
                outputFileArgument = arguments[index];
                break;
            default:
                throw new ArgumentException($"Unknown argument '{arguments[index]}'. Use --help for usage.");
        }
    }

    var templateDirectory = Path.GetDirectoryName(templatePath)!;
    var templateName = Path.GetFileNameWithoutExtension(templatePath);
    var templateExtension = Path.GetExtension(templatePath);
    var defaultOutputPath = Path.Combine(templateDirectory, templateName + "-rendered" + templateExtension);
    var outputPath = Path.GetFullPath(outputFileArgument ?? defaultOutputPath);
    var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    if (string.Equals(outputPath, templatePath, pathComparison))
        throw new ArgumentException("The output file must not overwrite the source template.");

    var context = LoadContext(dataFileArgument);
    var renderedContent = new Template(templatePath).Render(context);
    var outputDirectory = Path.GetDirectoryName(outputPath)!;
    Directory.CreateDirectory(outputDirectory);
    File.WriteAllText(outputPath, renderedContent);
    Console.WriteLine($"Rendered {templatePath} -> {outputPath}");

    return 0;
}

static Dictionary<string, object?> LoadContext(string? dataFile)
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

static object? ConvertJsonValue(JsonElement value)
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

static void PrintUsage()
{
    Console.WriteLine("RTemplates CLI - render one template file.");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  rtemplates <template-file> [--data <json-file>] [--output <output-file>]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --data <json-file>  Load variables from a JSON object (may be specified once).");
    Console.WriteLine("  --output <output-file>  Write rendered content to this file.");
    Console.WriteLine("  -h, --help  Show this help.");
    Console.WriteLine();
    Console.WriteLine("By default, output is written beside the template as <name>-rendered<extension>.");
}
