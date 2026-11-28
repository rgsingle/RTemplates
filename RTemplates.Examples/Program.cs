using RTemplates.Core;

var templateDirectory = Path.Combine(AppContext.BaseDirectory, "Templates");
var outputDirectory = Path.GetFullPath(args.Length > 0 ? args[0] : "RenderedExamples");
Directory.CreateDirectory(outputDirectory);

var examples = new[]
{
    new Example(
        "getting-started.md",
        new Dictionary<string, object>
        {
            ["projectName"] = "Northstar",
            ["owner"] = "Ada Lovelace",
            ["deliverables"] = new[] { "Template sources", "Rendered Markdown", "Repeatable reports" }
        }),
    new Example(
        "control-flow.md",
        new Dictionary<string, object>
        {
            ["isReady"] = true,
            ["pageCount"] = 3,
            ["checks"] = new[] { "Build succeeds", "Tests pass", "Docs are current" }
        }),
    new Example(
        "includes.md",
        new Dictionary<string, object>
        {
            ["team"] = new[] { "Ada Lovelace", "Grace Hopper", "Katherine Johnson" },
            ["role"] = "Contributor",
            ["reportTitle"] = "Project contributors"
        })
};

foreach (var example in examples)
{
    var templatePath = Path.Combine(templateDirectory, example.TemplateFile);
    var outputPath = Path.Combine(outputDirectory, example.TemplateFile);
    var renderedMarkdown = new Template(templatePath).Render(example.Context);
    File.WriteAllText(outputPath, renderedMarkdown);
    Console.WriteLine($"Rendered {outputPath}");
}

internal sealed record Example(string TemplateFile, Dictionary<string, object> Context);
