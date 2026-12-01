using RTemplates.Core;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Error: {exception.Message}");
            for (var cause = exception; cause != null; cause = cause.InnerException)
            {
                if (cause is not TemplateRenderException renderException)
                    continue;

                foreach (var frame in renderException.Frames)
                {
                    var location = frame.Location;
                    Console.Error.WriteLine(
                        $"  {frame.Kind} {frame.Target} at {location.SourcePath ?? "<template>"}:{location.Line}:{location.Column}");
                }
                break;
            }
            return 1;
        }
    }

    private static int Run(string[] arguments)
    {
        if (arguments.Length == 0 || arguments.Contains("--help", StringComparer.Ordinal) || arguments.Contains("-h", StringComparer.Ordinal))
        {
            PrintUsage();
            return arguments.Length == 0 ? 2 : 0;
        }

        // Dispatch named commands before interpreting the first token as a template path.
        if (string.Equals(arguments[0], "build", StringComparison.Ordinal))
            return RunBuild(arguments);

        if (arguments.Length > 1 && string.Equals(arguments[0], "check", StringComparison.Ordinal))
        {
            if (string.Equals(arguments[1], "template", StringComparison.Ordinal))
            {
                if (arguments.Length < 3)
                    throw new ArgumentException("Usage: rtemplates check template <template-file> [--data <json-or-yaml-file>] [--output <output-file>]");
                return RunSingleTemplate(arguments.Skip(2).ToArray(), check: true);
            }

            if (string.Equals(arguments[1], "manifest", StringComparison.Ordinal))
                return RunBuild(arguments.Skip(1).ToArray(), check: true);
        }

        return RunSingleTemplate(arguments);
    }

    /// <summary>
    /// Parses manifest arguments and builds or checks the selected destination.
    /// </summary>
    private static int RunBuild(string[] arguments, bool check = false)
    {
        var usage = check
            ? "Usage: rtemplates check manifest <manifest-file> --output <output-directory>"
            : "Usage: rtemplates build <manifest-file> --output <output-directory>";
        if (arguments.Length != 4)
            throw new ArgumentException(usage);

        var outputOptionIndex = Array.IndexOf(arguments, "--output", 1);
        if (outputOptionIndex < 0 ||
            outputOptionIndex > 2 ||
            outputOptionIndex >= arguments.Length - 1)
            throw new ArgumentException(usage);

        var manifestIndex = outputOptionIndex == 1 ? 3 : 1;
        var outputDirectoryIndex = outputOptionIndex + 1;
        if (manifestIndex >= arguments.Length ||
            arguments[manifestIndex].StartsWith("-", StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(arguments[outputDirectoryIndex]) ||
            arguments[outputDirectoryIndex].StartsWith("-", StringComparison.Ordinal))
            throw new ArgumentException(usage);

        if (check)
            ManifestBuilder.Check(arguments[manifestIndex], arguments[outputDirectoryIndex]);
        else
            ManifestBuilder.Build(arguments[manifestIndex], arguments[outputDirectoryIndex]);
        return 0;
    }

    /// <summary>
    /// Renders a single template, optionally omitting output publication.
    /// </summary>
    private static int RunSingleTemplate(string[] arguments, bool check = false)
    {
        var parsedArguments = ParseSingleTemplateArguments(arguments);
        var templateFileArgument = parsedArguments.TemplateFile;
        var templatePath = Path.GetFullPath(templateFileArgument);
        if (Directory.Exists(templatePath))
            throw new ArgumentException($"'{templateFileArgument}' is a directory. Specify an individual template file.");
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"Template file '{templateFileArgument}' was not found.", templatePath);

        var templateDirectory = Path.GetDirectoryName(templatePath)!;
        var templateName = Path.GetFileNameWithoutExtension(templatePath);
        var templateExtension = Path.GetExtension(templatePath);
        var defaultOutputPath = Path.Combine(templateDirectory, templateName + "-rendered" + templateExtension);
        var outputPath = Path.GetFullPath(parsedArguments.OutputFile ?? defaultOutputPath);
        var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(outputPath, templatePath, pathComparison))
            throw new ArgumentException("The output file must not overwrite the source template.");

        var context = DataContextLoader.Load(parsedArguments.DataFile);
        var renderedContent = new Template(templatePath).Render(context);
        if (check)
        {
            Console.WriteLine($"Checked {templatePath}");
            return 0;
        }

        var outputDirectory = Path.GetDirectoryName(outputPath)!;
        Directory.CreateDirectory(outputDirectory);
        File.WriteAllText(outputPath, renderedContent);
        Console.WriteLine($"Rendered {templatePath} -> {outputPath}");

        return 0;
    }

    private static SingleTemplateArguments ParseSingleTemplateArguments(string[] arguments)
    {
        var templateFile = arguments[0];
        if (templateFile.StartsWith("-", StringComparison.Ordinal))
            throw new ArgumentException("A template file must be the first argument.");

        string? dataFile = null;
        string? outputFile = null;
        for (var index = 1; index < arguments.Length; index++)
        {
            switch (arguments[index])
            {
                case "--data":
                    if (dataFile != null)
                        throw new ArgumentException("--data can only be specified once.");
                    dataFile = ReadOptionValue(arguments, ref index, "--data", "a JSON or YAML file path");
                    break;
                case "--output":
                    if (outputFile != null)
                        throw new ArgumentException("--output can only be specified once.");
                    outputFile = ReadOptionValue(arguments, ref index, "--output", "an output file path");
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{arguments[index]}'. Use --help for usage.");
            }
        }

        return new SingleTemplateArguments(templateFile, dataFile, outputFile);
    }

    private static string ReadOptionValue(string[] arguments, ref int index, string option, string expectedValue)
    {
        if (index + 1 >= arguments.Length ||
            string.IsNullOrWhiteSpace(arguments[index + 1]) ||
            arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
            throw new ArgumentException($"{option} requires {expectedValue}.");

        return arguments[++index];
    }

    private static void PrintUsage()
    {
        Console.WriteLine("RTemplates CLI - render a template or build from a manifest.");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  rtemplates <template-file> [--data <json-or-yaml-file>] [--output <output-file>]");
        Console.WriteLine("  rtemplates build <manifest-file> --output <output-directory>");
        Console.WriteLine("  rtemplates check template <template-file> [--data <json-or-yaml-file>] [--output <output-file>]");
        Console.WriteLine("  rtemplates check manifest <manifest-file> --output <output-directory>");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --data <json-or-yaml-file>  Load variables from JSON or YAML data (may be specified once).");
        Console.WriteLine("  --output <output-file>  (single-template) Write rendered content to this file.");
        Console.WriteLine("  build --output <output-directory>  (manifest) Write documents and index to this directory.");
        Console.WriteLine("  Manifest output-directory paths are resolved from the current working directory.");
        Console.WriteLine("  check renders without writing output files or creating output directories.");
        Console.WriteLine("  -h, --help  Show this help.");
        Console.WriteLine();
        Console.WriteLine("By default, output is written beside the template as <name>-rendered<extension>.");
        Console.WriteLine("Use 'rtemplates build <manifest-file> --output <directory>' to render related documents.");
    }

    private sealed record SingleTemplateArguments(string TemplateFile, string? DataFile, string? OutputFile);
}
