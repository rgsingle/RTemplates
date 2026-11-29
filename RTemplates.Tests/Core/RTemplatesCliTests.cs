using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RTemplates.Tests.Core;

[TestClass]
public class RTemplatesCliTests
{
    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void HelpOptionPrintsUsageAndSucceeds(string option)
    {
        var result = RunCli(option);

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.Contains(result.StandardOutput, "Usage:");
    }

    [TestMethod]
    public void MissingArgumentsPrintUsageAndReturnError()
    {
        var result = RunCli();

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.Contains(result.StandardOutput, "Usage:");
    }

    [TestMethod]
    public void BuildRequiresManifestAndOutputDirectory()
    {
        var missingManifest = RunCli("build");
        var missingOutput = RunCli("build", "manifest.json");
        var malformedOption = RunCli("build", "manifest.json", "--output");
        var extraArgument = RunCli("build", "manifest.json", "--output", "published", "unexpected");

        Assert.AreEqual(1, missingManifest.ExitCode);
        StringAssert.Contains(missingManifest.StandardError, "Usage: rtemplates build <manifest.json> --output <output-directory>");
        Assert.AreEqual(1, missingOutput.ExitCode);
        StringAssert.Contains(missingOutput.StandardError, "--output <output-directory>");
        Assert.AreEqual(1, malformedOption.ExitCode);
        StringAssert.Contains(malformedOption.StandardError, "--output <output-directory>");
        Assert.AreEqual(1, extraArgument.ExitCode);
        StringAssert.Contains(extraArgument.StandardError, "--output <output-directory>");
    }

    [TestMethod]
    public void RenderLoadsNestedJsonAndWritesCustomOutput()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = TestFile("NestedData.md");
            var dataPath = TestFile("NestedData.json");
            var outputPath = Path.Combine(directory, "published", "page.md");

            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("Ada|Build|7|2147483648|1.25|active|inactive|double", File.ReadAllText(outputPath));
            StringAssert.Contains(result.StandardOutput, "Rendered ");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderUsesDefaultOutputPathBesideTemplate()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = Path.Combine(directory, "page.txt");
            File.Copy(TestFile("Simple.txt"), templatePath);
            var expectedOutputPath = Path.Combine(directory, "page-rendered.txt");

            var result = RunCliFromDirectory(directory, templatePath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("Rendered content", File.ReadAllText(expectedOutputPath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderRejectsNonObjectJsonData()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = TestFile("Simple.txt");
            var dataPath = TestFile("NonObject.json");

            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "top-level object");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderRejectsMalformedJsonData()
    {
        var directory = CreateTestDirectory();
        try
        {
            var result = RunCliFromDirectory(directory, TestFile("Simple.txt"), "--data", TestFile("Malformed.json"));

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Error:");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderRejectsMissingDataFile()
    {
        var directory = CreateTestDirectory();
        try
        {
            var result = RunCliFromDirectory(directory, TestFile("Simple.txt"), "--data", Path.Combine(directory, "missing.json"));

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Error:");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderingJsonNullFailsWithTheTemplateExpressionError()
    {
        var directory = CreateTestDirectory();
        try
        {
            var result = RunCliFromDirectory(directory, TestFile("NullValue.md"), "--data", TestFile("NestedData.json"));

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "returned null");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [DataRow("--unknown", "Unknown argument")]
    [DataRow("--data", "--data requires")]
    [DataRow("--output", "--output requires")]
    public void RenderRejectsUnknownOrIncompleteOptions(string option, string expectedError)
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = TestFile("Simple.txt");
            var result = RunCliFromDirectory(directory, templatePath, option);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, expectedError);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderRejectsAnOptionWhereAPathValueIsRequired()
    {
        var directory = CreateTestDirectory();
        try
        {
            var result = RunCliFromDirectory(directory, TestFile("Simple.txt"), "--data", "--output", "page.md");

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "--data requires a JSON file path");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void DataOptionCanOnlyBeSpecifiedOnce()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = TestFile("Simple.txt");
            var dataPath = TestFile("EmptyData.json");
            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--data", dataPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "--data can only be specified once");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void OutputOptionCanOnlyBeSpecifiedOnce()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = TestFile("Simple.txt");
            var result = RunCliFromDirectory(directory, templatePath, "--output", "first.md", "--output", "second.md");

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "--output can only be specified once");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderRejectsDirectoryAsTemplate()
    {
        var directory = CreateTestDirectory();
        try
        {
            var result = RunCliFromDirectory(directory, directory);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Specify an individual template file");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderRejectsMissingTemplate()
    {
        var directory = CreateTestDirectory();
        try
        {
            var missingPath = Path.Combine(directory, "missing.md");
            var result = RunCliFromDirectory(directory, missingPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "was not found");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void RenderDoesNotOverwriteTemplate()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = Path.Combine(directory, "page.txt");
            File.Copy(TestFile("Simple.txt"), templatePath);
            var originalContent = File.ReadAllText(templatePath);
            var result = RunCliFromDirectory(directory, templatePath, "--output", templatePath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "must not overwrite the source template");
            Assert.AreEqual(originalContent, File.ReadAllText(templatePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRendersNestedOutputPathsAndDocumentNavigation()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("Overview body", "overview.md"),
                new ManifestEntry("First body", "chapters/first.md"),
                new ManifestEntry("Second body", "chapters/second.md"));

            var result = RunManifestBuild(directory, manifestPath);
            var outputDirectory = Path.Combine(directory, "published");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var index = File.ReadAllText(Path.Combine(outputDirectory, "index.md"));
            StringAssert.Contains(index, "- [overview](overview.md)");
            StringAssert.Contains(index, "- [first](chapters/first.md)");
            StringAssert.Contains(index, "- [second](chapters/second.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "chapters", "first.md")),
                "[index.md](../index.md) / first");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "chapters", "first.md")),
                "[← Previous: overview](../overview.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "chapters", "first.md")),
                "[Next: second →](second.md)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildUsesManifestArrayOrderForNavigationAndDerivesLabelsFromOutputPaths()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("Main body", "main.md"),
                new ManifestEntry("Early body", "children/early.md"),
                new ManifestEntry("Grandchild body", "children/grandchild.md"),
                new ManifestEntry("Tie B body", "children/tie-b.md"),
                new ManifestEntry("Tie A body", "children/tie-a.md"),
                new ManifestEntry("Late body", "children/late.md"),
                new ManifestEntry("Appendix body", "appendix.md"));

            var result = RunManifestBuild(directory, manifestPath);
            var outputDirectory = Path.Combine(directory, "published");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var index = File.ReadAllText(Path.Combine(outputDirectory, "index.md"));
            StringAssert.Contains(index, "- [main](main.md)");
            StringAssert.Contains(index, "- [early](children/early.md)");
            Assert.IsLessThan(
                index.IndexOf("- [early]", StringComparison.Ordinal),
                index.IndexOf("- [main]", StringComparison.Ordinal));
            Assert.IsLessThan(
                index.IndexOf("- [grandchild]", StringComparison.Ordinal),
                index.IndexOf("- [early]", StringComparison.Ordinal));

            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "main.md")),
                "[Next: early →](children/early.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "early.md")),
                "[Next: grandchild →](grandchild.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "grandchild.md")),
                "[Next: tie\\-b →](tie-b.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "tie-b.md")),
                "[Next: tie\\-a →](tie-a.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "tie-a.md")),
                "[Next: late →](late.md)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildWritesToTheOutputDirectoryPassedOnTheCommandLine()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "nested/first.md"));
            var result = RunCliFromDirectory(directory, "build", manifestPath, "--output", "custom-output");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsTrue(File.Exists(Path.Combine(directory, "custom-output", "index.md")));
            Assert.IsTrue(File.Exists(Path.Combine(directory, "custom-output", "nested", "first.md")));
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildAcceptsOutputOptionBeforeManifestArgument()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "first.md"));
            var result = RunCliFromDirectory(directory, "build", "--output", "custom-output", manifestPath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsTrue(File.Exists(Path.Combine(directory, "custom-output", "index.md")));
            Assert.IsTrue(File.Exists(Path.Combine(directory, "custom-output", "first.md")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildEscapesMarkdownOutputNamesInGeneratedNavigation()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("Parent body", "Parent [A].md"),
                new ManifestEntry("Chapter body", "nested/Chapter [A](bad).md"));

            var result = RunManifestBuild(directory, manifestPath);
            var outputDirectory = Path.Combine(directory, "published");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var index = File.ReadAllText(Path.Combine(outputDirectory, "index.md"));
            StringAssert.Contains(index, "# Documents");
            StringAssert.Contains(index, "- [Parent \\[A\\]](Parent%20%5BA%5D.md)");
            StringAssert.Contains(index, "- [Chapter \\[A\\]\\(bad\\)](nested/Chapter%20%5BA%5D%28bad%29.md)");
            Assert.AreEqual(1, index.Split('\n').Count(line => line.TrimStart().StartsWith("#", StringComparison.Ordinal)));

            var chapter = File.ReadAllText(Path.Combine(outputDirectory, "nested", "Chapter [A](bad).md"));
            StringAssert.Contains(chapter, "[index.md](../index.md) / Chapter \\[A\\]\\(bad\\)");
            StringAssert.Contains(chapter, "[← Previous: Parent \\[A\\]](../Parent%20%5BA%5D.md)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildDoesNotWriteAnyOutputWhenARenderFails()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("Rendered", "first.md"),
                new ManifestEntry("{{ missing }}", "second.md"));

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsDuplicateOutputPaths()
    {
        var duplicateOutputDirectory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(duplicateOutputDirectory,
                new ManifestEntry("First", "same.md"),
                new ManifestEntry("Second", "same.md"));
            var result = RunManifestBuild(duplicateOutputDirectory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Duplicate output path");
        }
        finally
        {
            Directory.Delete(duplicateOutputDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsOutputPathsThatConflictAsFileAndDirectory()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("Parent", "docs"),
                new ManifestEntry("Child", "docs/chapter.md"));
            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "overlap as files and directories");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsOutputThatWouldOverwriteNestedIncludeDependency()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("{% INCLUDE \"partials/shared.md\" %}", "partials/nested/deeper.md"));
            var templateDirectory = Path.Combine(directory, "Templates");
            var includePath = Path.Combine(templateDirectory, "partials", "nested", "deeper.md");
            var parentIncludePath = Path.Combine(templateDirectory, "partials", "shared.md");
            Directory.CreateDirectory(Path.GetDirectoryName(includePath)!);
            File.WriteAllText(parentIncludePath, "{% INCLUDE \"nested/deeper.md\" %}");
            File.WriteAllText(includePath, "nested partial");

            var result = RunCliFromDirectory(directory, "build", manifestPath, "--output", "Templates");

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "conflicts with template dependencies");
            Assert.AreEqual("nested partial", File.ReadAllText(includePath));
            Assert.AreEqual("{% INCLUDE \"nested/deeper.md\" %}", File.ReadAllText(parentIncludePath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsMissingTemplateOrDataFile()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "first.md"));
            var data = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            data["documents"]![0]!["data"] = "Data/missing.json";
            File.WriteAllText(manifestPath, data.ToJsonString());

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Data file for manifest document at position 0 was not found");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            data["documents"]![0]!["data"] = "Data/0.json";
            data["documents"]![0]!["template"] = "Templates/missing.md";
            File.WriteAllText(manifestPath, data.ToJsonString());

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Template for manifest document at position 0 was not found");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildReportsMalformedAndInvalidManifestFieldsClearly()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "first.md"));
            File.WriteAllText(manifestPath, "{");

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "contains invalid JSON or a value with the wrong type");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifestPath = CreateManifest(directory, new ManifestEntry("First", "first.md"));
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["documents"]![0]!.AsObject().Remove("data");
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "property 'data' must be a non-empty string");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifest["documents"]![0]!["data"] = 42;
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "contains invalid JSON or a value with the wrong type");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            File.WriteAllText(manifestPath, "{\"documents\":[null]}");

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "document at position 0 must be an object");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsUnknownAndDuplicateManifestProperties()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "first.md"));
            File.WriteAllText(manifestPath,
                "{\"documents\":[{\"template\":\"Templates/0.md\",\"data\":\"Data/0.json\",\"output\":\"first.md\",\"extra\":true}]}");

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "extra");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            File.WriteAllText(manifestPath,
                "{\"documents\":[{\"template\":\"Templates/0.md\",\"data\":\"Data/0.json\",\"output\":\"first.md\",\"output\":\"second.md\"}]}");

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError.ToLowerInvariant(), "duplicate");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsOutputPathsOutsideTheManifestOutputDirectory()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "../outside.md"));
            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "must stay inside the output directory");
            Assert.IsFalse(File.Exists(Path.Combine(directory, "outside.md")));
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static CliResult RunCli(params string[] arguments) => RunCliFromDirectory(Path.GetTempPath(), arguments);

    private static CliResult RunManifestBuild(string workingDirectory, string manifestPath) =>
        RunCliFromDirectory(workingDirectory, "build", manifestPath, "--output", "published");

    private static CliResult RunCliFromDirectory(string workingDirectory, params string[] arguments)
    {
        var projectPath = FindRepositoryRoot();
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--no-build");
        startInfo.ArgumentList.Add("--configuration");
        startInfo.ArgumentList.Add(new DirectoryInfo(AppContext.BaseDirectory).Parent?.Name
            ?? throw new InvalidOperationException("Could not determine the test build configuration from the output directory."));
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(Path.Combine(projectPath, "RTemplates", "RTemplates.csproj"));
        startInfo.ArgumentList.Add("--");
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start the RTemplates CLI process.");
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(30000))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail("The RTemplates CLI process did not exit within 30 seconds.");
        }

        Task.WaitAll(standardOutput, standardError);
        return new CliResult(process.ExitCode, standardOutput.Result, standardError.Result);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RTemplates", "RTemplates.csproj")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("Could not find the RTemplates project from the test output directory.");
    }

    private static string CreateTestDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"RTemplates.Cli.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string TestFile(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "Templates", "Cli", fileName);

    private static string CreateManifest(string directory, params ManifestEntry[] documents)
    {
        var templatesDirectory = Path.Combine(directory, "Templates");
        var dataDirectory = Path.Combine(directory, "Data");
        Directory.CreateDirectory(templatesDirectory);
        Directory.CreateDirectory(dataDirectory);
        var manifestDocuments = documents.Select((document, index) =>
        {
            var templatePath = $"Templates/{index}.md";
            var dataPath = $"Data/{index}.json";
            File.WriteAllText(Path.Combine(directory, templatePath), document.Template);
            File.WriteAllText(Path.Combine(directory, dataPath), "{}");
            return new
            {
                template = templatePath,
                data = dataPath,
                output = document.Output
            };
        }).ToArray();

        var manifestPath = Path.Combine(directory, "manifest.json");
        var manifest = new
        {
            documents = manifestDocuments
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest));
        return manifestPath;
    }

    private sealed record ManifestEntry(string Template, string Output);

    private sealed record CliResult(int ExitCode, string StandardOutput, string StandardError);
}
