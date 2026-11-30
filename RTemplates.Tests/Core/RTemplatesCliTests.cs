using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RTemplates.Tests.Core;

/// <summary>
/// Verifies command-line rendering and manifest publication behavior.
/// </summary>
[TestClass]
public class RTemplatesCliTests
{
    /// <summary>
    /// Verifies JSON numeric formatting and rejection of date strings through the CLI.
    /// </summary>
    [TestMethod]
    public void EmitFormatsJsonNumbersButRejectsDateStrings()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = Path.Combine(directory, "entry.txt");
            var dataPath = Path.Combine(directory, "data.json");
            var outputPath = Path.Combine(directory, "result.txt");
            File.WriteAllText(dataPath, "{\"amount\":1234.5,\"date\":\"2024-01-02\"}");
            File.WriteAllText(templatePath, "{% EMIT FORMAT \"N2\" VALUE amount %}");
            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("1,234.50", File.ReadAllText(outputPath));

            File.WriteAllText(templatePath, "{% EMIT FORMAT \"O\" VALUE date %}");
            result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "does not support type");
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies help options print command usage and exit successfully.
    /// </summary>
    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void HelpOptionPrintsUsageAndSucceeds(string option)
    {
        var result = RunCli(option);

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.Contains(result.StandardOutput, "Usage:");
    }

    /// <summary>
    /// Verifies a missing command reports usage and returns the documented error code.
    /// </summary>
    [TestMethod]
    public void MissingArgumentsPrintUsageAndReturnError()
    {
        var result = RunCli();

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.Contains(result.StandardOutput, "Usage:");
    }

    /// <summary>
    /// Verifies manifest build arguments require a manifest and output option.
    /// </summary>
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

    /// <summary>
    /// Verifies nested JSON values render into an explicitly selected output file.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Renders a FOREACH source through nested objects and arrays loaded from JSON.
    /// </summary>
    [TestMethod]
    public void RenderForEachReadsChainedNestedJson()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = Path.Combine(directory, "nested-foreach.txt");
            var dataPath = Path.Combine(directory, "nested-foreach.json");
            var outputPath = Path.Combine(directory, "nested-output.txt");
            File.WriteAllText(templatePath,
                "{% FOREACH step IN procedure[\"details\"][\"groups\"][0][\"steps\"] INDEX n %}" +
                "{{ n }}={{ step }};{% ENDFOREACH %}");
            File.WriteAllText(dataPath,
                "{\"procedure\":{\"details\":{\"groups\":[{\"steps\":[\"build\",\"ship\"]}]}}}");

            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("0=build;1=ship;", File.ReadAllText(outputPath));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a template without an output option uses its conventional rendered filename.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies data files must contain a JSON object rather than another root value.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies malformed JSON data is reported as a command failure.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a missing data source is reported without rendering output.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a null expression preserves the template expression error contract.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies render and check errors show the source and actual include site.
    /// </summary>
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void RenderFailuresReportSourceAndIncludeChain(bool manifest, bool check)
    {
        var directory = CreateTestDirectory();
        try
        {
            var entrySource = "{% INCLUDE \"child.md\" %}";
            string entry;
            string child;
            CliResult result;
            if (manifest)
            {
                var manifestPath = CreateManifest(directory, new ManifestEntry(entrySource, "page.md"));
                entry = Path.Combine(directory, "Templates", "0.md");
                child = Path.Combine(directory, "Templates", "child.md");
                File.WriteAllText(child, "\n{{ @ }}");
                result = check
                    ? RunCliFromDirectory(directory, "check", "manifest", manifestPath, "--output", "published")
                    : RunManifestBuild(directory, manifestPath);
                if (check)
                    StringAssert.Contains(result.StandardError, "Manifest document at position 0");
                Assert.IsFalse(File.Exists(Path.Combine(directory, "published", "page.md")));
            }
            else
            {
                entry = Path.Combine(directory, "entry.md");
                child = Path.Combine(directory, "child.md");
                File.WriteAllText(entry, entrySource);
                File.WriteAllText(child, "\n{{ @ }}");
                result = check
                    ? RunCliFromDirectory(directory, "check", "template", entry)
                    : RunCliFromDirectory(directory, entry);
                Assert.IsFalse(File.Exists(Path.Combine(directory, "entry-rendered.md")));
            }

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Error:");
            StringAssert.Contains(result.StandardError, $"{child}:2:5");
            StringAssert.Contains(result.StandardError, $"INCLUDE {child} at {entry}:1:1");
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies unknown and incomplete single-template options report clear CLI errors.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies an option token cannot be consumed as another option's path value.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies the data option cannot be supplied more than once.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies the output option cannot be supplied more than once.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a directory is rejected as a single-template source.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a missing entry template is reported as a command failure.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies single-template rendering cannot overwrite its source.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies manifest builds preserve nested layouts and generated navigation links.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies manifest array order controls index, previous, and next relationships.
    /// </summary>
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
#if NET6_0
            Assert.IsTrue(
                index.IndexOf("- [main]", StringComparison.Ordinal)
                    < index.IndexOf("- [early]", StringComparison.Ordinal));
            Assert.IsTrue(
                index.IndexOf("- [early]", StringComparison.Ordinal)
                    < index.IndexOf("- [grandchild]", StringComparison.Ordinal));
#else
            Assert.IsLessThan(
                index.IndexOf("- [early]", StringComparison.Ordinal),
                index.IndexOf("- [main]", StringComparison.Ordinal));
            Assert.IsLessThan(
                index.IndexOf("- [grandchild]", StringComparison.Ordinal),
                index.IndexOf("- [early]", StringComparison.Ordinal));
#endif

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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies the command-line output directory controls all generated paths.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies the build output option can precede the manifest path.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies generated Markdown labels and links escape special filename characters.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a render failure prevents every manifest output from being published.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies duplicate manifest output paths are rejected.
    /// </summary>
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
            DeleteTestDirectory(duplicateOutputDirectory);
        }
    }

    /// <summary>
    /// Verifies output files and directories cannot overlap within a manifest.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies manifest files are copied byte-for-byte and checked without publishing.
    /// </summary>
    [TestMethod]
    public void ManifestFilesCopyArbitraryBytesAndCheckWithoutPublishing()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory, new ManifestEntry("Document", "page.md"));
            var sourcePath = Path.Combine(directory, "asset.bin");
            var originalBytes = new byte[] { 0, 1, 0x7f, 0x80, 0xff };
            File.WriteAllBytes(sourcePath, originalBytes);
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["files"] = new JsonArray
            {
                new JsonObject { ["source"] = "asset.bin", ["output"] = "assets/asset.bin" }
            };
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            var outputDirectory = Path.Combine(directory, "published");
            var check = RunCliFromDirectory(directory, "check", "manifest", manifestPath, "--output", outputDirectory);
            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.IsFalse(Directory.Exists(outputDirectory));

            var build = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(0, build.ExitCode, build.StandardError);
            CollectionAssert.AreEqual(originalBytes, File.ReadAllBytes(Path.Combine(outputDirectory, "assets", "asset.bin")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies copied file outputs obey output-root, collision, and source-protection rules.
    /// </summary>
    [TestMethod]
    public void ManifestFilesRejectUnsafeAndConflictingPaths()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory, new ManifestEntry("Document", "page.md"));
            File.WriteAllText(Path.Combine(directory, "asset.txt"), "asset");
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;

            manifest["files"] = new JsonArray
            {
                new JsonObject { ["source"] = "asset.txt", ["output"] = "../outside.txt" }
            };
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            var result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "must stay inside the output directory");
            Assert.IsFalse(File.Exists(Path.Combine(directory, "outside.txt")));

            manifest["files"] = new JsonArray
            {
                new JsonObject { ["source"] = "asset.txt", ["output"] = "page.md" }
            };
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Duplicate output path");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifest["files"] = new JsonArray
            {
                new JsonObject { ["source"] = "asset.txt", ["output"] = "Templates/0.md" }
            };
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            result = RunCliFromDirectory(directory, "build", manifestPath, "--output", directory);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "manifest source files");
            Assert.AreEqual("Document", File.ReadAllText(Path.Combine(directory, "Templates", "0.md")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies malformed copied-file entries and missing sources fail before publication.
    /// </summary>
    [TestMethod]
    public void ManifestFilesRejectMalformedDefinitionsAndMissingSources()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory, new ManifestEntry("Document", "page.md"));
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            var outputDirectory = Path.Combine(directory, "published");

            manifest["files"] = JsonValue.Create("not an array");
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            var result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "property 'files' must be an array");

            manifest["files"] = new JsonArray
            {
                new JsonObject { ["source"] = "asset.txt", ["output"] = "asset.txt", ["unknown"] = true }
            };
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Unrecognized manifest file at position 0 property 'unknown'");

            manifest["files"] = new JsonArray
            {
                new JsonObject { ["source"] = "missing.txt", ["output"] = "asset.txt" }
            };
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Source file for manifest file at position 0 was not found");
            Assert.IsFalse(Directory.Exists(outputDirectory));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies manifest output cannot overwrite a nested include dependency.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies missing manifest templates and data files fail before rendering.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies malformed manifests and invalid document field types report clear errors.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies strict manifest deserialization rejects unknown and duplicate fields.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies manifest outputs cannot escape the selected publication directory.
    /// </summary>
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
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies global and document imports plus parameter overlays produce specialized procedures.
    /// </summary>
    [TestMethod]
    public void BuildImportsReusableDefinitionsAndAppliesDocumentParameters()
    {
        var directory = CreateTestDirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(directory, "Templates", "Definitions"));
            Directory.CreateDirectory(Path.Combine(directory, "Data"));
            File.WriteAllText(
                Path.Combine(directory, "Templates", "Definitions", "common.md"),
                "{% DEFINE \"setup\" WITH equipment %}Setup {{ equipment }};{% ENDDEFINE %}");
            File.WriteAllText(
                Path.Combine(directory, "Templates", "Definitions", "procedure.md"),
                "{% DEFINE \"procedure\" WITH equipment, limit %}" +
                "{% CALL \"setup\" WITH equipment %}Verify {{ limit }};{% ENDDEFINE %}");
            File.WriteAllText(
                Path.Combine(directory, "Templates", "run.md"),
                "{% CALL \"procedure\" WITH equipment, limit %}");
            File.WriteAllText(
                Path.Combine(directory, "Data", "base.json"),
                "{\"equipment\":\"base\",\"limit\":1}");
            File.WriteAllText(
                Path.Combine(directory, "manifest.json"),
                @"{
  ""imports"": [""Templates/Definitions/common.md""],
  ""documents"": [
    {
      ""template"": ""Templates/run.md"",
      ""imports"": [""Templates/Definitions/procedure.md""],
      ""data"": ""Data/base.json"",
      ""parameters"": { ""equipment"": ""scope"", ""limit"": 0.25 },
      ""output"": ""scope.md""
    },
    {
      ""template"": ""Templates/run.md"",
      ""imports"": [""Templates/Definitions/procedure.md""],
      ""data"": ""Data/base.json"",
      ""parameters"": { ""equipment"": ""meter"", ""limit"": 2 },
      ""output"": ""meter.md""
    }
  ]
}");

            var result = RunManifestBuild(directory, Path.Combine(directory, "manifest.json"));

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var first = File.ReadAllText(Path.Combine(directory, "published", "scope.md"));
            var second = File.ReadAllText(Path.Combine(directory, "published", "meter.md"));
            StringAssert.Contains(first, "Setup scope;Verify 0.25;");
            StringAssert.Contains(second, "Setup meter;Verify 2;");
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies non-object document parameters fail before manifest publication starts.
    /// </summary>
    [TestMethod]
    public void BuildRejectsNonObjectParametersBeforeWritingOutputs()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory, new ManifestEntry("Body", "body.md"));
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["documents"]![0]!["parameters"] = new JsonArray("not an object");
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "parameters' must be a JSON object");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies malformed or wrong-typed definition import arrays are rejected.
    /// </summary>
    [TestMethod]
    [DataRow("null", "array")]
    [DataRow("\"Definitions/common.md\"", "array")]
    [DataRow("[42]", "non-empty string")]
    [DataRow("[\"\"]", "non-empty string")]
    public void BuildRejectsInvalidDefinitionImportArrays(string importsJson, string error)
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory, new ManifestEntry("Body", "body.md"));
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["imports"] = JsonNode.Parse(importsJson);
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, error);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies generated outputs cannot overwrite a manifest definition dependency.
    /// </summary>
    [TestMethod]
    public void BuildRejectsOutputThatWouldOverwriteManifestDefinitionImport()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory, new ManifestEntry("Body", "definitions/common.md"));
            var definitionPath = Path.Combine(directory, "Definitions", "common.md");
            Directory.CreateDirectory(Path.GetDirectoryName(definitionPath)!);
            File.WriteAllText(definitionPath, "{% DEFINE \"common\" %}Common{% ENDDEFINE %}");
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["imports"] = new JsonArray("Definitions/common.md");
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            var result = RunCliFromDirectory(directory, "build", manifestPath, "--output", directory);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "manifest source files");
            Assert.AreEqual(
                "{% DEFINE \"common\" %}Common{% ENDDEFINE %}",
                File.ReadAllText(definitionPath));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies the format-neutral command renders the HTML example and its relative partial.
    /// </summary>
    [TestMethod]
    public void SingleTemplateRendersHtmlExample()
    {
        var directory = CreateTestDirectory();
        try
        {
            var root = FindRepositoryRoot();
            var source = Path.Combine(root, "Examples", "HtmlSite");
            var output = Path.Combine(directory, "page.html");
            var result = RunCliFromDirectory(directory, Path.Combine(source, "single.html"),
                "--data", Path.Combine(source, "data.json"), "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var html = File.ReadAllText(output);
            StringAssert.Contains(html, "<h1>Offline documentation</h1>");
            StringAssert.Contains(html, "rendered from an HTML template");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies standalone mixed-format output, heading IDs, escaping, and relative navigation.
    /// </summary>
    [TestMethod]
    public void ManifestBuildsStandaloneMixedFormatSite()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CreateHtmlManifest(directory);
            File.WriteAllText(Path.Combine(directory, "page.html"),
                "<h1 id=\"kept\">A &amp; B</h1><h2>Repeat</h2><h2>Repeat</h2><h2 id=\"kept\">Duplicate</h2>");
            File.WriteAllText(Path.Combine(directory, "page.md"),
                "# Markdown title\n\n<script>alert('unsafe')</script>\n\n**bold**");
            var result = RunManifestBuild(directory, manifest);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var output = Path.Combine(directory, "published");
            var html = File.ReadAllText(Path.Combine(output, "sub", "A & B.html"));
            StringAssert.Contains(html, "<style>");
            StringAssert.Contains(html, "<script defer>");
            StringAssert.Contains(html, "href=\"../index.html\"");
            StringAssert.Contains(html, "href=\"../guide.html\"");
            StringAssert.Contains(html, "A &amp; B");
            StringAssert.Contains(html, "href=\"#kept\"");
            StringAssert.Contains(html, "id=\"repeat\"");
            StringAssert.Contains(html, "id=\"repeat-2\"");
            StringAssert.Contains(html, "id=\"duplicate\"");
            var markdownHtml = File.ReadAllText(Path.Combine(output, "guide.html"));
            StringAssert.Contains(markdownHtml, "<strong>bold</strong>");
            Assert.IsFalse(markdownHtml.Contains("<script>alert", StringComparison.Ordinal));
            StringAssert.Contains(markdownHtml, "href=\"sub/A%20%26%20B.html\"");
            StringAssert.Contains(File.ReadAllText(Path.Combine(output, "index.html")), "notes.md");
            StringAssert.Contains(File.ReadAllText(Path.Combine(output, "index.md")), "sub/A%20%26%20B.html");
            StringAssert.Contains(File.ReadAllText(Path.Combine(output, "notes.md")), "index.md");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies the example site contains a standalone HTML page for every project documentation topic.
    /// </summary>
    [TestMethod]
    public void ExampleHtmlSiteBuildsFullProjectDocumentation()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = Path.Combine(FindRepositoryRoot(), "Examples", "HtmlSite", "manifest.json");
            var outputDirectory = Path.Combine(directory, "published");
            var result = RunCliFromDirectory(directory, "build", manifest, "--output", outputDirectory);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            foreach (var page in new[]
            {
                "getting-started", "expressions", "comments-and-whitespace", "conditionals", "for-loops",
                "foreach-loops", "includes", "reusable-procedures", "manifests", "cli", "errors", "html-sites"
            })
                Assert.IsTrue(File.Exists(Path.Combine(outputDirectory, "docs", page + ".html")), page);

            var manifestPage = File.ReadAllText(Path.Combine(outputDirectory, "docs", "manifests.html"));
            StringAssert.Contains(manifestPage, "Copied-file outputs participate in the same collision");
            StringAssert.Contains(manifestPage, "href=\"html-sites.html\"");
            Assert.IsTrue(File.Exists(Path.Combine(outputDirectory, "HtmlKit", "shell.html")));
            Assert.IsTrue(File.Exists(Path.Combine(outputDirectory, "HtmlKit", "partials", "head.html")));
            Assert.IsTrue(File.Exists(Path.Combine(outputDirectory, "HtmlKit", "partials", "body.html")));
            var shellTemplate = File.ReadAllText(Path.Combine(outputDirectory, "HtmlKit", "shell.html"));
            StringAssert.Contains(shellTemplate, "{% DEFINE \"document\"");
            StringAssert.Contains(shellTemplate, "{% INCLUDE \"partials/head.html\"");
            StringAssert.Contains(shellTemplate, "{% CALL \"document\"");
            CollectionAssert.AreEqual(
                File.ReadAllBytes(Path.Combine(FindRepositoryRoot(), "HtmlKit", "site.css")),
                File.ReadAllBytes(Path.Combine(outputDirectory, "HtmlKit", "site.css")));

            var procedurePage = File.ReadAllText(Path.Combine(outputDirectory, "procedures", "inspection.html"));
            StringAssert.Contains(procedurePage, "<title>inspection</title>");
            StringAssert.Contains(procedurePage, "<main id=\"main\">");
            Assert.IsFalse(procedurePage.Contains("RTEMPLATES:", StringComparison.Ordinal));
            StringAssert.Contains(procedurePage, "data-procedure-step");
            StringAssert.Contains(procedurePage, "data-step-confirm");
            StringAssert.Contains(procedurePage, "setAttribute(\"aria-live\", \"polite\")");
            StringAssert.Contains(procedurePage, "DOMContentLoaded");
            StringAssert.Contains(procedurePage, "button.disabled = confirmation !== null && !confirmation.checked;");
            StringAssert.Contains(procedurePage, ".focus()");
            StringAssert.Contains(procedurePage, "Next step");
            StringAssert.Contains(procedurePage, "Finish procedure");
            StringAssert.Contains(procedurePage, "display: list-item !important");
            foreach (var step in new[]
            {
                "Step 1: Identify the instrument",
                "Step 2: Inspect the setup",
                "Step 3: Record a reference reading",
                "Step 4: Record the disposition"
            })
                StringAssert.Contains(procedurePage, step);
            Assert.IsFalse(procedurePage.Contains("class=\"procedure-step\" hidden", StringComparison.Ordinal));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies invalid HTML configurations and collisions fail before writing any outputs.
    /// </summary>
    [TestMethod]
    public void HtmlManifestRejectsInvalidConfigurationAndDependencyCollision()
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path))!;
            manifest["documents"]![0]!["format"] = "invalid";
            File.WriteAllText(path, manifest.ToJsonString());
            var invalid = RunManifestBuild(directory, path);
            Assert.AreEqual(1, invalid.ExitCode);
            StringAssert.Contains(invalid.StandardError, "format");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifest["documents"]![0]!["format"] = "html";
            manifest["documents"]![0]!["output"] = "index.html";
            File.WriteAllText(path, manifest.ToJsonString());
            var collision = RunManifestBuild(directory, path);
            Assert.AreEqual(1, collision.ExitCode);
            StringAssert.Contains(collision.StandardError, "Duplicate output path");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifest["documents"]![0]!["output"] = "page.html";
            File.WriteAllText(path, manifest.ToJsonString());
            var overlap = RunCliFromDirectory(directory, "build", path, "--output", directory);
            Assert.AreEqual(1, overlap.ExitCode);
            StringAssert.Contains(overlap.StandardError, "manifest source files");
            Assert.AreEqual("<h1>HTML</h1>", File.ReadAllText(Path.Combine(directory, "page.html")));

            manifest["documents"]![0]!["output"] = "partials/head.html";
            manifest["files"]!.AsArray().RemoveAt(3);
            File.WriteAllText(path, manifest.ToJsonString());
            var kitDirectory = Path.Combine(FindRepositoryRoot(), "HtmlKit");
            var kitDependencyCollision = RunCliFromDirectory(
                directory, "check", "manifest", path, "--output", kitDirectory);
            Assert.AreEqual(1, kitDependencyCollision.ExitCode);
            StringAssert.Contains(kitDependencyCollision.StandardError, "template dependencies");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies invalid shell templates and unsafe closing tags in kit assets fail before publication.
    /// </summary>
    [TestMethod]
    public void HtmlManifestRejectsUnsafeKitAssets()
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path))!;
            var script = Path.Combine(directory, "script.js");
            File.WriteAllText(script, "const text = '</script>';");
            manifest["files"]![2]!["source"] = script;
            File.WriteAllText(path, manifest.ToJsonString());
            var result = RunManifestBuild(directory, path);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "closing script tag");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            var shell = Path.Combine(directory, "shell.html");
            File.WriteAllText(shell, "<html>{% CALL \"missing\" %}</html>");
            manifest["files"]![0]!["source"] = shell;
            File.WriteAllText(path, manifest.ToJsonString());
            result = RunManifestBuild(directory, path);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Definition 'missing' was not found");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies an HTML-only build omits the Markdown index and protects kit dependencies.
    /// </summary>
    [TestMethod]
    public void HtmlOnlyBuildProtectsKitAssetsAndUsesHtmlIndex()
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path))!;
            var documents = manifest["documents"]!.AsArray();
            documents.RemoveAt(2);
            documents.RemoveAt(1);
            File.WriteAllText(path, manifest.ToJsonString());
            var result = RunManifestBuild(directory, path);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsTrue(File.Exists(Path.Combine(directory, "published", "index.html")));
            Assert.IsFalse(File.Exists(Path.Combine(directory, "published", "index.md")));

            var style = Path.Combine(directory, "style.html");
            File.WriteAllText(style, "body { color: black; }");
            manifest["files"]![1]!["source"] = style;
            documents[0]!["output"] = "STYLE.html";
            File.WriteAllText(path, manifest.ToJsonString());
            result = RunCliFromDirectory(directory, "build", path, "--output", directory);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "manifest source files");
            Assert.AreEqual("body { color: black; }", File.ReadAllText(style));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies HTML output requires the reserved kit files and no longer accepts htmlKit configuration.
    /// </summary>
    [TestMethod]
    public void HtmlManifestRequiresKitFilesAndRejectsHtmlKitConfiguration()
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path)!);
            manifest!["files"]!.AsArray().RemoveAt(0);
            File.WriteAllText(path, manifest.ToJsonString());

            var result = RunManifestBuild(directory, path);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "HtmlKit/shell.html");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifest = JsonNode.Parse(File.ReadAllText(path))!;
            manifest["files"]!.AsArray().Insert(0, new JsonObject
            {
                ["source"] = Path.Combine(FindRepositoryRoot(), "HtmlKit", "shell.html"),
                ["output"] = "HtmlKit/shell.html"
            });
            manifest["htmlKit"] = new JsonObject
            {
                ["shell"] = "HtmlKit/shell.html",
                ["style"] = "HtmlKit/site.css",
                ["script"] = "HtmlKit/site.js"
            };
            File.WriteAllText(path, manifest.ToJsonString());

            result = RunManifestBuild(directory, path);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "htmlKit");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies malformed explicit formats are rejected instead of selecting the legacy default.
    /// </summary>
    [TestMethod]
    public void HtmlManifestRejectsNullFormatAndWrongExtension()
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path))!;
            manifest["documents"]![0]!["format"] = null;
            File.WriteAllText(path, manifest.ToJsonString());
            var result = RunManifestBuild(directory, path);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "format");
            manifest["documents"]![0]!["format"] = "html";
            manifest["documents"]![0]!["output"] = "wrong.md";
            File.WriteAllText(path, manifest.ToJsonString());
            result = RunManifestBuild(directory, path);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "extension");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies the manifest itself cannot be overwritten by a generated HTML document.
    /// </summary>
    [TestMethod]
    public void HtmlManifestCannotOverwriteItsManifestFile()
    {
        var directory = CreateTestDirectory();
        try
        {
            var oldPath = CreateHtmlManifest(directory);
            var path = Path.Combine(directory, "manifest.html");
            var manifest = JsonNode.Parse(File.ReadAllText(oldPath))!;
            manifest["documents"]![0]!["output"] = "manifest.html";
            var original = manifest.ToJsonString();
            File.WriteAllText(path, original);
            var result = RunCliFromDirectory(directory, "build", path, "--output", directory);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "manifest source files");
            Assert.AreEqual(original, File.ReadAllText(path));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Rejects case-only collisions between HTML outputs, indexes, and output directories.
    /// </summary>
    [TestMethod]
    [DataRow("guide.html", "GUIDE.html", "Duplicate output path")]
    [DataRow("INDEX.html", "guide.html", "Duplicate output path")]
    [DataRow("folder.html", "FOLDER.HTML/guide.html", "overlap as files and directories")]
    public void HtmlManifestRejectsCaseOnlyOutputCollisions(string first, string second, string error)
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path))!;
            manifest["documents"]![0]!["output"] = first;
            manifest["documents"]![1]!["output"] = second;
            File.WriteAllText(path, manifest.ToJsonString());

            var result = RunManifestBuild(directory, path);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, error);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Protects transitive include files from case-only output collisions.
    /// </summary>
    [TestMethod]
    public void HtmlManifestRejectsCaseOnlyIncludeCollision()
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CreateHtmlManifest(directory);
            var manifest = JsonNode.Parse(File.ReadAllText(path))!;
            var partialDirectory = Path.Combine(directory, "parts");
            Directory.CreateDirectory(partialDirectory);
            var partial = Path.Combine(partialDirectory, "fragment.html");
            File.WriteAllText(partial, "<h1>Included</h1>");
            File.WriteAllText(Path.Combine(directory, "page.html"), "{% INCLUDE \"parts/fragment.html\" %}");
            manifest["documents"]![0]!["output"] = "PARTS/FRAGMENT.html";
            File.WriteAllText(path, manifest.ToJsonString());

            var result = RunCliFromDirectory(directory, "build", path, "--output", directory);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "template dependencies");
            Assert.AreEqual("<h1>Included</h1>", File.ReadAllText(partial));
            Assert.IsFalse(File.Exists(Path.Combine(directory, "index.html")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies manifest checking handles HTML encoding and preserves render diagnostics without publishing.
    /// </summary>
    [TestMethod]
    public void CheckHtmlManifestRendersSafelyAndReportsIncludeFailures()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CreateHtmlManifest(directory);
            var template = Path.Combine(directory, "page.html");
            var partial = Path.Combine(directory, "partial.html");
            var output = Path.Combine(directory, "published");
            File.WriteAllText(Path.Combine(directory, "data.json"), "{\"value\":\"<tag>&\"}");
            File.WriteAllText(template, "{% INCLUDE \"partial.html\" %}");
            File.WriteAllText(partial, "<h1>{% EMIT HTML VALUE value %}</h1>");

            var check = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", output);
            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.IsFalse(Directory.Exists(output));

            var build = RunManifestBuild(directory, manifest);
            Assert.AreEqual(0, build.ExitCode, build.StandardError);
            var page = Path.Combine(output, "sub", "A & B.html");
            var original = File.ReadAllText(page);
            StringAssert.Contains(original, "&lt;tag&gt;&amp;");

            File.WriteAllText(partial, "<h1>{% EMIT HTML VALUE missing %}</h1>");
            check = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", output);
            Assert.AreEqual(1, check.ExitCode);
            StringAssert.Contains(check.StandardError, "partial.html");
            StringAssert.Contains(check.StandardError, "INCLUDE");
            StringAssert.Contains(check.StandardError, "position 0");
            Assert.AreEqual(original, File.ReadAllText(page));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Creates a mixed-format manifest using the repository kit and isolated source files.
    /// </summary>
    private static string CreateHtmlManifest(string directory)
    {
        var kit = Path.Combine(FindRepositoryRoot(), "HtmlKit");
        File.WriteAllText(Path.Combine(directory, "page.html"), "<h1>HTML</h1>");
        File.WriteAllText(Path.Combine(directory, "page.md"), "# Markdown");
        File.WriteAllText(Path.Combine(directory, "data.json"), "{}");
        var manifest = new JsonObject
        {
            ["files"] = new JsonArray
            {
                new JsonObject { ["source"] = Path.Combine(kit, "shell.html"), ["output"] = "HtmlKit/shell.html" },
                new JsonObject { ["source"] = Path.Combine(kit, "site.css"), ["output"] = "HtmlKit/site.css" },
                new JsonObject { ["source"] = Path.Combine(kit, "site.js"), ["output"] = "HtmlKit/site.js" },
                new JsonObject { ["source"] = Path.Combine(kit, "partials", "head.html"), ["output"] = "HtmlKit/partials/head.html" },
                new JsonObject { ["source"] = Path.Combine(kit, "partials", "body.html"), ["output"] = "HtmlKit/partials/body.html" }
            },
            ["documents"] = new JsonArray
            {
                new JsonObject { ["template"] = "page.html", ["data"] = "data.json", ["output"] = "sub/A & B.html", ["format"] = "html" },
                new JsonObject { ["template"] = "page.md", ["data"] = "data.json", ["output"] = "guide.html", ["format"] = "markdown-to-html" },
                new JsonObject { ["template"] = "page.md", ["data"] = "data.json", ["output"] = "notes.md", ["format"] = "markdown" }
            }
        };
        var path = Path.Combine(directory, "manifest.json");
        File.WriteAllText(path, manifest.ToJsonString());
        return path;
    }

    /// <summary>
    /// Checks render with data while leaving both existing and absent outputs untouched.
    /// </summary>
    [TestMethod]
    public void CheckTemplateRendersWithoutPublishing()
    {
        var directory = CreateTestDirectory();
        try
        {
            var output = Path.Combine(directory, "existing.txt");
            File.WriteAllText(output, "keep");
            var result = RunCliFromDirectory(directory, "check", "template", TestFile("NestedData.md"),
                "--data", TestFile("NestedData.json"), "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            StringAssert.Contains(result.StandardOutput, "Checked ");
            Assert.AreEqual("keep", File.ReadAllText(output));

            result = RunCliFromDirectory(directory, "check", "template", TestFile("NestedData.md"),
                "--data", TestFile("NestedData.json"), "--output", "absent/page.md");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "absent")));

            var source = Path.Combine(directory, "page.txt");
            File.WriteAllText(source, "body");
            result = RunCliFromDirectory(directory, "check", "template", "page.txt");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsFalse(File.Exists(Path.Combine(directory, "page-rendered.txt")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Checks report data, dependency and render errors without creating output directories.
    /// </summary>
    [TestMethod]
    public void CheckTemplateReportsFailuresWithoutPublishing()
    {
        var directory = CreateTestDirectory();
        try
        {
            var template = Path.Combine(directory, "page.txt");
            var output = Path.Combine(directory, "out", "page.txt");
            File.WriteAllText(template, "{{ missing }}");
            var result = RunCliFromDirectory(directory, "check", "template", template, "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "out")));

            File.WriteAllText(template, "{% INCLUDE \"missing.md\" %}");
            result = RunCliFromDirectory(directory, "check", "template", template, "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing.md");

            File.WriteAllText(template, "{% INCLUDE \"page.txt\" %}");
            result = RunCliFromDirectory(directory, "check", "template", template, "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError.ToLowerInvariant(), "circular");

            File.WriteAllText(template, "body");
            result = RunCliFromDirectory(directory, "check", "template", template, "--data", TestFile("Malformed.json"), "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Error:");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "out")));

            result = RunCliFromDirectory(directory, "check", "template", template, "--output", template);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "must not overwrite");
            Assert.AreEqual("body", File.ReadAllText(template));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Checks manifest imports and parameter overlays without touching destination files.
    /// </summary>
    [TestMethod]
    public void CheckManifestRendersImportsAndParametersWithoutPublishing()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("{% CALL \"show\" WITH name %}", "page.md"));
            File.WriteAllText(Path.Combine(directory, "library.md"),
                "{% DEFINE \"show\" WITH name %}{{ name }}{% ENDDEFINE %}");
            File.WriteAllText(Path.Combine(directory, "Data", "0.json"), "{\"name\":null}");
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["imports"] = new JsonArray("library.md");
            manifest["documents"]![0]!["parameters"] = new JsonObject { ["name"] = "Ada" };
            File.WriteAllText(manifestPath, manifest.ToJsonString());

            var outputDirectory = Path.Combine(directory, "published");
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(Path.Combine(outputDirectory, "page.md"), "keep page");
            File.WriteAllText(Path.Combine(outputDirectory, "index.md"), "keep index");
            var result = RunCliFromDirectory(directory, "check", "manifest", "--output", "published", "manifest.json");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            StringAssert.Contains(result.StandardOutput, "Checked manifest");
            Assert.AreEqual("keep page", File.ReadAllText(Path.Combine(outputDirectory, "page.md")));
            Assert.AreEqual("keep index", File.ReadAllText(Path.Combine(outputDirectory, "index.md")));

            result = RunCliFromDirectory(directory, "check", "manifest", "manifest.json", "--output", "absent");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "absent")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Checks reject the same manifest output conflicts as builds.
    /// </summary>
    [TestMethod]
    [DataRow("same.md", "same.md", "Duplicate output path")]
    [DataRow("docs", "docs/page.md", "overlap as files and directories")]
    [DataRow("index.md", "other.md", "Duplicate output path")]
    [DataRow("../outside.md", "other.md", "must stay inside")]
    public void CheckManifestRejectsOutputConflicts(string first, string second, string error)
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CreateManifest(directory, new ManifestEntry("First", first), new ManifestEntry("Second", second));
            var result = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", "published");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, error);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Checks manifest rendering and dependency errors before any output is published.
    /// </summary>
    [TestMethod]
    public void CheckManifestRejectsRenderAndDependencyFailures()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CreateManifest(directory, new ManifestEntry("first", "first.md"),
                new ManifestEntry("{{ missing }}", "second.md"));
            var result = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", "published");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing");
            StringAssert.Contains(result.StandardError, "document at position 1");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            var dependency = Path.Combine(directory, "Templates", "partial.md");
            File.WriteAllText(Path.Combine(directory, "Templates", "1.md"), "{% INCLUDE \"partial.md\" %}");
            File.WriteAllText(dependency, "keep partial");
            var data = JsonNode.Parse(File.ReadAllText(manifest))!;
            data["documents"]![1]!["output"] = "partial.md";
            File.WriteAllText(manifest, data.ToJsonString());
            result = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", "Templates");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "template dependencies");
            Assert.AreEqual("keep partial", File.ReadAllText(dependency));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Checks validate arguments without reserving the existing template filename check.
    /// </summary>
    [TestMethod]
    public void CheckCommandArgumentsAndLegacyFilename()
    {
        var directory = CreateTestDirectory();
        try
        {
            var result = RunCliFromDirectory(directory, "check", "manifest", "manifest.json");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Usage: rtemplates check manifest");
            result = RunCliFromDirectory(directory, "check", "template");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Usage: rtemplates check template");
            result = RunCliFromDirectory(directory, "check", "template", "page", "--data", "one", "--data", "two");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "--data can only be specified once");
            result = RunCliFromDirectory(directory, "check", "template", "--help");
            Assert.AreEqual(0, result.ExitCode);
            StringAssert.Contains(result.StandardOutput, "rtemplates check manifest");

            File.WriteAllText(Path.Combine(directory, "check"), "legacy");
            result = RunCliFromDirectory(directory, "check", "--output", "legacy.txt");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("legacy", File.ReadAllText(Path.Combine(directory, "legacy.txt")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies checked-in documentation exactly matches the application-generated source set.
    /// </summary>
    [TestMethod]
    public void GeneratedDocumentationIsFresh()
    {
        var repositoryRoot = FindRepositoryRoot();
        var generatedDirectory = CreateTestDirectory();
        try
        {
            var manifest = Path.Combine(
                repositoryRoot,
                "Examples",
                "Templates",
                "Docs",
                "manifest.json");
            var result = RunCliFromDirectory(
                repositoryRoot,
                "build",
                manifest,
                "--output",
                generatedDirectory);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            AssertDirectoriesMatch(
                Path.Combine(repositoryRoot, "Docs"),
                generatedDirectory);
        }
        finally
        {
            DeleteTestDirectory(generatedDirectory);
        }
    }

    /// <summary>
    /// Runs the CLI with the system temporary directory as its working directory.
    /// </summary>
    private static CliResult RunCli(params string[] arguments) => RunCliFromDirectory(Path.GetTempPath(), arguments);

    /// <summary>
    /// Compares file sets and UTF-8 text content between checked-in and generated documentation.
    /// </summary>
    private static void AssertDirectoriesMatch(string expectedDirectory, string actualDirectory)
    {
        var expectedFiles = Directory.GetFiles(expectedDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(expectedDirectory, path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        var actualFiles = Directory.GetFiles(actualDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(actualDirectory, path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.AreEqual(expectedFiles, actualFiles, "Generated documentation file sets differ.");
        foreach (var relativePath in expectedFiles)
        {
            Assert.AreEqual(
                File.ReadAllText(Path.Combine(expectedDirectory, relativePath)),
                File.ReadAllText(Path.Combine(actualDirectory, relativePath)),
                $"Generated documentation differs for '{relativePath}'.");
        }
    }

    /// <summary>
    /// Runs a manifest build into the conventional test publication directory.
    /// </summary>
    private static CliResult RunManifestBuild(string workingDirectory, string manifestPath) =>
        RunCliFromDirectory(workingDirectory, "build", manifestPath, "--output", "published");

    /// <summary>
    /// Runs the CLI for the test assembly's target framework and captures its complete process result.
    /// </summary>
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
        startInfo.ArgumentList.Add("--framework");
        startInfo.ArgumentList.Add(new DirectoryInfo(AppContext.BaseDirectory).Name);
        startInfo.ArgumentList.Add("--");
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start the RTemplates CLI process.");
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        var timedOut = !process.WaitForExit(30000);
        if (timedOut)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // The process exited between the timeout and termination attempt.
            }
        }

        process.WaitForExit();
        Task.WaitAll(standardOutput, standardError);
        if (timedOut)
        {
            Assert.Fail(
                "The RTemplates CLI process did not exit within 30 seconds." +
                $"{Environment.NewLine}Standard output: {standardOutput.Result}{Environment.NewLine}" +
                $"Standard error: {standardError.Result}");
        }

        return new CliResult(process.ExitCode, standardOutput.Result, standardError.Result);
    }

    /// <summary>
    /// Locates the repository root from the compiled test output directory.
    /// </summary>
    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RTemplates", "RTemplates.csproj")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("Could not find the RTemplates project from the test output directory.");
    }

    /// <summary>
    /// Creates an isolated temporary directory for a CLI scenario.
    /// </summary>
    private static string CreateTestDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"RTemplates.Cli.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }

    /// <summary>
    /// Deletes a test directory after allowing transient process handles to close.
    /// </summary>
    private static void DeleteTestDirectory(string directory)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Delete(directory, recursive: true);
                return;
            }
            catch (IOException) when (attempt < 20)
            {
                Thread.Sleep(100);
            }
            catch (UnauthorizedAccessException) when (attempt < 20)
            {
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>
    /// Resolves a copied CLI template fixture by filename.
    /// </summary>
    private static string TestFile(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "Templates", "Cli", fileName);

    /// <summary>
    /// Creates a minimal manifest, source templates, and empty JSON data files for a scenario.
    /// </summary>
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

    /// <summary>
    /// Describes template text and its desired manifest output path.
    /// </summary>
    private sealed record ManifestEntry(string Template, string Output);

    /// <summary>
    /// Captures the exit code and standard streams from one CLI process.
    /// </summary>
    private sealed record CliResult(int ExitCode, string StandardOutput, string StandardError);
}
