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
    public void BuildRequiresExactlyOneSuiteManifest()
    {
        var missingManifest = RunCli("build");
        var extraArgument = RunCli("build", "suite.json", "unexpected");

        Assert.AreEqual(1, missingManifest.ExitCode);
        StringAssert.Contains(missingManifest.StandardError, "Usage: rtemplates build <suite.json>");
        Assert.AreEqual(1, extraArgument.ExitCode);
        StringAssert.Contains(extraArgument.StandardError, "Usage: rtemplates build <suite.json>");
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
    public void BuildRendersNestedSuiteWithRelativeLinksAndDocumentNavigation()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(directory,
                new SuiteDocument("overview", "Overview", "Overview body", "overview.md", null, 0),
                new SuiteDocument("first", "First chapter", "First body", "chapters/first.md", "overview", 1),
                new SuiteDocument("second", "Second chapter", "Second body", "chapters/second.md", "overview", 2));

            var result = RunCliFromDirectory(directory, "build", manifestPath);
            var outputDirectory = Path.Combine(directory, "published");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "index.md")),
                "  - [First chapter](chapters/first.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "chapters", "first.md")),
                "[Docs](../index.md) / [Overview](../overview.md) / First chapter");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "chapters", "first.md")),
                "[← Previous: Overview](../overview.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "chapters", "first.md")),
                "[Next: Second chapter →](second.md)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildOrdersNavigationByHierarchySiblingOrderAndManifestTieBreak()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(directory,
                new SuiteDocument("main", "Main", "Main body", "main.md", null, 20),
                new SuiteDocument("late", "Late child", "Late body", "children/late.md", "main", 7),
                new SuiteDocument("tie-b", "Tie B", "Tie B body", "children/tie-b.md", "main", 5),
                new SuiteDocument("early", "Early child", "Early body", "children/early.md", "main", 2),
                new SuiteDocument("grandchild", "Grandchild", "Grandchild body", "children/grandchild.md", "early", -10),
                new SuiteDocument("tie-a", "Tie A", "Tie A body", "children/tie-a.md", "main", 5),
                new SuiteDocument("appendix", "Appendix", "Appendix body", "appendix.md", null, 1));

            var result = RunCliFromDirectory(directory, "build", manifestPath);
            var outputDirectory = Path.Combine(directory, "published");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var index = File.ReadAllText(Path.Combine(outputDirectory, "index.md"));
            StringAssert.Contains(index, "- [Appendix]");
            StringAssert.Contains(index, "- [Main]");
            StringAssert.Contains(index, "  - [Early child]");
            StringAssert.Contains(index, "    - [Grandchild]");
            Assert.IsLessThan(
                index.IndexOf("- [Main]", StringComparison.Ordinal),
                index.IndexOf("- [Appendix]", StringComparison.Ordinal));
            Assert.IsLessThan(
                index.IndexOf("  - [Early child]", StringComparison.Ordinal),
                index.IndexOf("- [Main]", StringComparison.Ordinal));
            Assert.IsLessThan(
                index.IndexOf("    - [Grandchild]", StringComparison.Ordinal),
                index.IndexOf("  - [Early child]", StringComparison.Ordinal));

            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "main.md")),
                "[Next: Early child →](children/early.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "early.md")),
                "[Next: Grandchild →](grandchild.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "grandchild.md")),
                "[Next: Tie B →](tie-b.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "tie-b.md")),
                "[Next: Tie A →](tie-a.md)");
            StringAssert.Contains(File.ReadAllText(Path.Combine(outputDirectory, "children", "tie-a.md")),
                "[Next: Late child →](late.md)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildEscapesMarkdownTitlesAndKeepsGeneratedNavigationSingleLine()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(directory, "Docs #1\n#Injected",
                new SuiteDocument("parent", "Parent *A*\n##fake", "Parent body", "parent.md", null, 0),
                new SuiteDocument("chapter", "Chapter [A](bad)\n## Injected", "Chapter body", "nested/chapter.md", "parent", 1));

            var result = RunCliFromDirectory(directory, "build", manifestPath);
            var outputDirectory = Path.Combine(directory, "published");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var index = File.ReadAllText(Path.Combine(outputDirectory, "index.md"));
            StringAssert.Contains(index, "# Docs \\#1 \\#Injected");
            StringAssert.Contains(index, "- [Parent \\*A\\* \\#\\#fake](parent.md)");
            StringAssert.Contains(index, "  - [Chapter \\[A\\]\\(bad\\) \\#\\# Injected](nested/chapter.md)");
            Assert.AreEqual(1, index.Split('\n').Count(line => line.TrimStart().StartsWith("#", StringComparison.Ordinal)));

            var chapter = File.ReadAllText(Path.Combine(outputDirectory, "nested", "chapter.md"));
            StringAssert.Contains(chapter,
                "[Docs \\#1 \\#Injected](../index.md) / [Parent \\*A\\* \\#\\#fake](../parent.md) / Chapter \\[A\\]\\(bad\\) \\#\\# Injected");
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
            var manifestPath = CreateSuite(directory,
                new SuiteDocument("first", "First", "Rendered", "first.md", null, 0),
                new SuiteDocument("second", "Second", "{{ missing }}", "second.md", null, 1));

            var result = RunCliFromDirectory(directory, "build", manifestPath);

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
    public void BuildRejectsDuplicateIdsAndOutputPaths()
    {
        var duplicateIdDirectory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(duplicateIdDirectory,
                new SuiteDocument("same", "First", "First", "first.md", null, 0),
                new SuiteDocument("same", "Second", "Second", "second.md", null, 1));
            var result = RunCliFromDirectory(duplicateIdDirectory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Duplicate document id");
        }
        finally
        {
            Directory.Delete(duplicateIdDirectory, recursive: true);
        }

        var duplicateOutputDirectory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(duplicateOutputDirectory,
                new SuiteDocument("first", "First", "First", "same.md", null, 0),
                new SuiteDocument("second", "Second", "Second", "same.md", null, 1));
            var result = RunCliFromDirectory(duplicateOutputDirectory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Duplicate output path");
        }
        finally
        {
            Directory.Delete(duplicateOutputDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsUnknownParentsAndParentCycles()
    {
        var unknownParentDirectory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(unknownParentDirectory,
                new SuiteDocument("first", "First", "First", "first.md", "missing", 0));
            var result = RunCliFromDirectory(unknownParentDirectory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "unknown parent id 'missing'");
        }
        finally
        {
            Directory.Delete(unknownParentDirectory, recursive: true);
        }

        var cycleDirectory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(cycleDirectory,
                new SuiteDocument("first", "First", "First", "first.md", "second", 0),
                new SuiteDocument("second", "Second", "Second", "second.md", "first", 1));
            var result = RunCliFromDirectory(cycleDirectory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Parent cycle");
        }
        finally
        {
            Directory.Delete(cycleDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsMissingTemplateOrDataFile()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(directory,
                new SuiteDocument("first", "First", "First", "first.md", null, 0));
            var data = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            data["documents"]![0]!["data"] = "Data/missing.json";
            File.WriteAllText(manifestPath, data.ToJsonString());

            var result = RunCliFromDirectory(directory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Data file for document 'first' was not found");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            data["documents"]![0]!["data"] = "Data/first.json";
            data["documents"]![0]!["template"] = "Templates/missing.md";
            File.WriteAllText(manifestPath, data.ToJsonString());

            result = RunCliFromDirectory(directory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Template for document 'first' was not found");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void BuildRejectsOutputPathsOutsideTheSuiteOutputDirectory()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateSuite(directory,
                new SuiteDocument("first", "First", "First", "../outside.md", null, 0));
            var result = RunCliFromDirectory(directory, "build", manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "must stay inside the suite output directory");
            Assert.IsFalse(File.Exists(Path.Combine(directory, "outside.md")));
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static CliResult RunCli(params string[] arguments) => RunCliFromDirectory(Path.GetTempPath(), arguments);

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

    private static string CreateSuite(string directory, params SuiteDocument[] documents) =>
        CreateSuite(directory, "Docs", documents);

    private static string CreateSuite(string directory, string suiteTitle, params SuiteDocument[] documents)
    {
        var templatesDirectory = Path.Combine(directory, "Templates");
        var dataDirectory = Path.Combine(directory, "Data");
        Directory.CreateDirectory(templatesDirectory);
        Directory.CreateDirectory(dataDirectory);
        foreach (var document in documents)
        {
            File.WriteAllText(Path.Combine(templatesDirectory, $"{document.Id}.md"), document.Template);
            File.WriteAllText(Path.Combine(dataDirectory, $"{document.Id}.json"), "{}");
        }

        var manifestPath = Path.Combine(directory, "suite.json");
        var manifest = new
        {
            title = suiteTitle,
            outputDirectory = "published",
            documents = documents.Select(document => new
            {
                id = document.Id,
                title = document.Title,
                template = $"Templates/{document.Id}.md",
                data = $"Data/{document.Id}.json",
                output = document.Output,
                parentId = document.ParentId,
                order = document.Order
            })
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest));
        return manifestPath;
    }

    private sealed record SuiteDocument(
        string Id,
        string Title,
        string Template,
        string Output,
        string? ParentId,
        int Order);

    private sealed record CliResult(int ExitCode, string StandardOutput, string StandardError);
}
