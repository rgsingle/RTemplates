using System.Diagnostics;
using System.Text.RegularExpressions;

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
            var templatePath = CliFixture("EmitFormatsJsonNumbersButRejectsDateStrings", "entry.txt");
            var dataPath = CliFixture("EmitFormatsJsonNumbersButRejectsDateStrings", "data.json");
            var outputPath = Path.Combine(directory, "result.txt");


            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("1,234.50", File.ReadAllText(outputPath));

            templatePath = CliFixture("EmitFormatsJsonNumbersButRejectsDateStrings", "entry-2.txt");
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
        StringAssert.Contains(missingManifest.StandardError, "Usage: rtemplates build <manifest-file> --output <output-directory>");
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
    /// Verifies YAML mappings, sequences, and typed scalar values render through standalone data loading.
    /// </summary>
    [TestMethod]
    public void RenderLoadsNestedYamlAndConvertsScalarTypes()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = CliFixture("RenderLoadsNestedYamlAndConvertsScalarTypes", "yaml.txt");
            var dataPath = CliFixture("RenderLoadsNestedYamlAndConvertsScalarTypes", "data.yml");
            var outputPath = Path.Combine(directory, "yaml-output.txt");



            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("Ada Lovelace|build|compile|enabled|12.50", File.ReadAllText(outputPath));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// <summary>
    /// Verifies scalars in nested mappings and sequences alongside quoted comments and colons.
    /// </summary>
    [TestMethod]
    public void RenderLoadsNestedYamlBlockScalarsAndQuotedValues()
    {
        var directory = CreateTestDirectory();
        try
        {
            var template = CliFixture("RenderLoadsNestedYamlBlockScalarsAndQuotedValues", "entry.txt");
            var data = CliFixture("RenderLoadsNestedYamlBlockScalarsAndQuotedValues", "data.yml");
            var output = Path.Combine(directory, "output.txt");



            var result = RunCliFromDirectory(directory, template, "--data", data, "--output", output);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("first second|one\ntwo|café: # intact|a: # b|it's: # fine", File.ReadAllText(output));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies equivalent JSON and YAML data produce identical rendered engineering content.
    /// </summary>
    [TestMethod]
    public void EquivalentJsonAndYamlDataRenderIdentically()
    {
        var directory = CreateTestDirectory();
        try
        {
            var template = CliFixture("EquivalentJsonAndYamlDataRenderIdentically", "entry.txt");
            var json = CliFixture("EquivalentJsonAndYamlDataRenderIdentically", "data.json");
            var yaml = CliFixture("EquivalentJsonAndYamlDataRenderIdentically", "data.yaml");




            foreach (var data in new[] { json, yaml })
            {
                var output = Path.Combine(directory, Path.GetFileName(data) + ".out");
                var result = RunCliFromDirectory(directory, template, "--data", data, "--output", output);
                Assert.AreEqual(0, result.ExitCode, result.StandardError);
                Assert.AreEqual("Calibration|active|voltage:12.50;current:0.25;|2147483648|007", File.ReadAllText(output));
            }
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies a JSON manifest can reference YAML data during both check and build.
    /// </summary>
    [TestMethod]
    public void ManifestBuildAndCheckLoadYamlData()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CliFixture("ManifestYaml", "manifest.json");

            var check = RunCliFromDirectory(directory, "check", "manifest", manifestPath, "--output", "published");
            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            var build = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(0, build.ExitCode, build.StandardError);
            Assert.AreEqual("Grace|publish safely", File.ReadAllText(Path.Combine(directory, "published", "page.md")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies equivalent manifests share imports, overlays, copying, and non-publishing checks.
    /// </summary>
    [TestMethod]
    [DataRow(".yaml")]
    [DataRow(".YML")]
    public void EquivalentYamlAndJsonManifestsBuildAndCheck(string extension)
    {
        var directory = CreateTestDirectory();
        try
        {
            var json = CliFixture("YamlManifests", "manifest.json");
            var yaml = CliFixture("YamlManifests", "manifest" + extension);
            var bytes = new byte[] { 0, 128, 255 };
            foreach (var manifest in new[] { json, yaml })
            {
                var output = Path.Combine(directory, Path.GetFileName(manifest) + "-out");
                var check = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", output);
                Assert.AreEqual(0, check.ExitCode, check.StandardError);
                Assert.IsFalse(Directory.Exists(output));
                var build = RunCliFromDirectory(directory, "build", manifest, "--output", output);
                Assert.AreEqual(0, build.ExitCode, build.StandardError);
                Assert.AreEqual("global|local|replacement|new|first", File.ReadAllText(Path.Combine(output, "page.txt")));
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Path.Combine(output, "assets", "asset.bin")));
            }
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies YAML syntax and manifest validation failures happen before any output is written.
    /// </summary>
    [TestMethod]
    [DataRow("invalid-01.yaml", "Duplicate mapping key")]
    [DataRow("invalid-02.yaml", "Flow collections")]
    [DataRow("invalid-03.yaml", "top-level YAML value")]
    [DataRow("invalid-04.yaml", "missing the required 'documents'")]
    [DataRow("invalid-05.yaml", "at least one document")]
    [DataRow("invalid-06.yaml", "wrong type")]
    [DataRow("invalid-07.yaml", "Unrecognized manifest document property")]
    [DataRow("invalid-08.yaml", "must stay inside")]
    [DataRow("invalid-09.yaml", "Duplicate output path")]
    [DataRow("invalid-10.yaml", "parameters")]
    public void YamlManifestRejectsInvalidInputWithoutPublishing(string fileName, string expected)
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture("InvalidYamlManifests", fileName);
            foreach (var check in new[] { true, false })
            {
                var result = check
                    ? RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", "published")
                    : RunManifestBuild(directory, manifest);
                Assert.AreEqual(1, result.ExitCode);
                StringAssert.Contains(result.StandardError, expected);
                Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
            }
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies YAML parser errors identify the manifest path and source position.
    /// </summary>
    [TestMethod]
    public void YamlManifestSyntaxErrorsIdentifySource()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture("InvalidYamlManifests", "invalid-01.yaml");
            var result = RunManifestBuild(directory, manifest);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, $"YAML manifest file '{manifest}'");
            StringAssert.Contains(result.StandardError, "line 3, column 5");
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies the checked-in YAML example produces the same files as its JSON counterpart.
    /// </summary>
    [TestMethod]
    public void ExampleYamlManifestMatchesJson()
    {
        var directory = CreateTestDirectory();
        try
        {
            var examples = Path.Combine(FindRepositoryRoot(), "Examples");
            foreach (var format in new[] { "json", "yaml" })
            {
                var result = RunCliFromDirectory(directory, "build", Path.Combine(examples, "manifest." + format), "--output", format);
                Assert.AreEqual(0, result.ExitCode, result.StandardError);
            }
            var jsonOutput = Path.Combine(directory, "json");
            var yamlOutput = Path.Combine(directory, "yaml");
            var files = Directory.GetFiles(jsonOutput, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(jsonOutput, path)).OrderBy(path => path).ToArray();
            CollectionAssert.AreEqual(files, Directory.GetFiles(yamlOutput, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(yamlOutput, path)).OrderBy(path => path).ToArray());
            foreach (var file in files)
                CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(jsonOutput, file)), File.ReadAllBytes(Path.Combine(yamlOutput, file)));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies empty sequences remain iterable inside mappings and sequences.
    /// </summary>
    [TestMethod]
    public void RenderLoadsEmptyYamlSequences()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = CliFixture("RenderLoadsEmptyYamlSequences", "empty.txt");
            var dataPath = CliFixture("RenderLoadsEmptyYamlSequences", "empty.yaml");
            var outputPath = Path.Combine(directory, "result.txt");



            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath, "--output", outputPath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("start||helloworldend", File.ReadAllText(outputPath));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies malformed YAML reports its source location.
    /// </summary>
    [TestMethod]
    public void RenderRejectsMalformedYamlWithSourceLocation()
    {
        var directory = CreateTestDirectory();
        try
        {
            var templatePath = TestFile("Simple.txt");
            var dataPath = CliFixture("RenderRejectsMalformedYamlWithSourceLocation", "malformed.yaml");


            var result = RunCliFromDirectory(directory, templatePath, "--data", dataPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "malformed.yaml");
            StringAssert.Contains(result.StandardError, "line 2");
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies data files with extensions other than JSON and YAML are rejected.
    /// </summary>
    [TestMethod]
    public void RenderRejectsUnsupportedDataFileExtensions()
    {
        var directory = CreateTestDirectory();
        try
        {
            var dataPath = CliFixture("RenderRejectsUnsupportedDataFileExtensions", "data.txt");


            var result = RunCliFromDirectory(directory, TestFile("Simple.txt"), "--data", dataPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "unsupported extension");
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
            var templatePath = CliFixture("RenderForEachReadsChainedNestedJson", "nested-foreach.txt");
            var dataPath = CliFixture("RenderForEachReadsChainedNestedJson", "nested-foreach.json");
            var outputPath = Path.Combine(directory, "nested-output.txt");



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
            // The default output is created beside the source, so this test needs an isolated copy.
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
            var entry = CliFixture("SourceDiagnostics", "entry.md");
            var child = CliFixture("SourceDiagnostics", "child.md");
            CliResult result;
            if (manifest)
            {
                var manifestPath = CliFixture("SourceDiagnostics", "manifest.json");
                result = check
                    ? RunCliFromDirectory(directory, "check", "manifest", manifestPath, "--output", "published")
                    : RunManifestBuild(directory, manifestPath);
                if (check)
                    StringAssert.Contains(result.StandardError, "Manifest document at position 0");
                Assert.IsFalse(File.Exists(Path.Combine(directory, "published", "page.md")));
            }
            else
            {
                result = check
                    ? RunCliFromDirectory(directory, "check", "template", entry)
                    : RunCliFromDirectory(directory, entry);
                Assert.IsFalse(File.Exists(Path.Combine(Path.GetDirectoryName(entry)!, "entry-rendered.md")));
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
            StringAssert.Contains(result.StandardError, "--data requires a JSON or YAML file path");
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
            // Exercise source-overwrite protection without risking the checked-in fixture.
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
    /// Writes rendered text unchanged regardless of source or output extension.
    /// </summary>
    [TestMethod]
    public void ManifestWritesMixedOutputsVerbatimWithoutGeneratedFiles()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture("MixedOutputs", "manifest.json");
            var check = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", "published");
            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            var result = RunManifestBuild(directory, manifest);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var output = Path.Combine(directory, "published");
            Assert.AreEqual("# Markdown\n\n<script>x & y</script>\n", File.ReadAllText(Path.Combine(output, "nested", "page.html")));
            Assert.AreEqual("<h1>HTML & text</h1>\n", File.ReadAllText(Path.Combine(output, "page.md")));
            Assert.AreEqual("  plain text\n\n", File.ReadAllText(Path.Combine(output, "page.bin")));
            Assert.IsFalse(File.Exists(Path.Combine(output, "index.md")));
            Assert.IsFalse(File.Exists(Path.Combine(output, "index.html")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Allows indexes as explicit outputs rather than reserving or generating them.
    /// </summary>
    [TestMethod]
    public void ManifestAllowsExplicitIndexDocuments()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture("ManifestAllowsExplicitIndexDocuments", "manifest.json");
            var result = RunManifestBuild(directory, manifest);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("# Index", File.ReadAllText(Path.Combine(directory, "published", "index.md")));
            Assert.AreEqual("<title>Index</title>", File.ReadAllText(Path.Combine(directory, "published", "index.html")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Rejects obsolete format fields before publishing, including null values.
    /// </summary>
    [TestMethod]
    public void ManifestRejectsFormatProperties()
    {
        var directory = CreateTestDirectory();
        try
        {
            foreach (var value in new[] { "markdown", "html", "markdown-to-html", "null" })
            {
                var path = CliFixture("ManifestValidation", $"format-{value}.json");
                var result = RunManifestBuild(directory, path);
                Assert.AreEqual(1, result.ExitCode);
                StringAssert.Contains(result.StandardError, "format");
                Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));
            }
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Builds the explicitly authored HTML site with its linked assets and procedure.
    /// </summary>
    [TestMethod]
    public void ExampleHtmlSiteBuildsAuthoredPages()
    {
        var directory = CreateTestDirectory();
        try
        {
            var root = FindRepositoryRoot();
            var manifest = Path.Combine(root, "Examples", "HtmlSite", "manifest.json");
            var output = Path.Combine(directory, "published");
            var check = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", output);
            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.IsFalse(Directory.Exists(output));
            var result = RunCliFromDirectory(directory, "build", manifest, "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var index = File.ReadAllText(Path.Combine(output, "index.html"));
            StringAssert.Contains(index, "<h1>Offline documentation</h1>");
            StringAssert.Contains(index, "<title>Offline documentation</title>");
            StringAssert.Contains(index, "rendered from an HTML template and YAML data");
            StringAssert.Contains(index, "Document ID:</strong> ENG-TRN-001");
            StringAssert.Contains(index, "href=\"procedures/inspection.html\"");
            StringAssert.Contains(index, "aria-label=\"Document index\"");
            StringAssert.Contains(index, "<caption>Requirements example</caption>");
            StringAssert.Contains(index, "<th scope=\"row\">REQ-001</th>");
            StringAssert.Contains(index, "id=\"req-inspection\">REQ-TRN-003: Inspect the setup</h3>");
            StringAssert.Contains(index, "href=\"#req-inspection\">REQ-TRN-003</a>");
            StringAssert.Contains(index, "href=\"procedures/inspection.html#inspection-title\">Bench instrument inspection procedure</a>");
            StringAssert.Contains(index, "Not performed (training example)");
            StringAssert.Contains(index, "Procedure reference (no execution evidence)");
            StringAssert.Contains(index, "<dt>V</dt>");
            StringAssert.Contains(index, "href=\"#figure-setup\"");
            StringAssert.Contains(index, "<figure class=\"engineering-figure\" id=\"figure-setup\">");
            StringAssert.Contains(index, "<img src=\"data:image/svg+xml,");
            StringAssert.Contains(index, "<figcaption>Figure 1. Illustrative inspection setup.</figcaption>");
            StringAssert.Contains(index, "<caption>Revision history</caption>");
            StringAssert.Contains(index, "Write-Output &quot;&lt;ready&gt; &amp; checked&quot;");
            StringAssert.Contains(index, "data-copy-code");
            StringAssert.Contains(index, "href=\"assets/site.css\"");
            Assert.IsTrue(index.IndexOf("<title>", StringComparison.Ordinal) >= 0 &&
                index.IndexOf("<title>", StringComparison.Ordinal) < index.IndexOf("<nav ", StringComparison.Ordinal) &&
                index.IndexOf("<nav ", StringComparison.Ordinal) < index.IndexOf("<main ", StringComparison.Ordinal));
            var procedure = File.ReadAllText(Path.Combine(output, "procedures", "inspection.html"));
            StringAssert.Contains(procedure, "<title>Inspection procedure</title>");
            StringAssert.Contains(procedure, "href=\"../index.html\"");
            StringAssert.Contains(procedure, "src=\"../assets/site.js\"");
            StringAssert.Contains(procedure, "href=\"../assets/site.css\"");
            Assert.IsTrue(procedure.IndexOf("<nav ", StringComparison.Ordinal) >= 0 &&
                procedure.IndexOf("<nav ", StringComparison.Ordinal) < procedure.IndexOf("<main ", StringComparison.Ordinal) &&
                procedure.IndexOf("<h1", StringComparison.Ordinal) > procedure.IndexOf("<main ", StringComparison.Ordinal) &&
                procedure.IndexOf("<h1", StringComparison.Ordinal) < procedure.IndexOf("data-procedure ", StringComparison.Ordinal));
            StringAssert.Contains(procedure, "data-procedure-step");
            StringAssert.Contains(procedure, "id=\"inspection-title\">Bench instrument inspection</h2>");
            StringAssert.Contains(procedure, "data-step-confirm");
            StringAssert.Contains(procedure, "data-step-result=\"manual\"");
            StringAssert.Contains(procedure, "data-step-result=\"numeric\"");
            StringAssert.Contains(procedure, "data-step-result=\"file-regex\"");
            StringAssert.Contains(procedure, "data-result-pattern=\"^STATUS:\\s*PASS$\"");
            Assert.IsFalse(procedure.Contains("data-result-timeout-seconds", StringComparison.Ordinal));
            StringAssert.Contains(procedure, "name=\"report-file\" data-result-file");
            StringAssert.Contains(procedure, "aria-current=\"page\">Inspection procedure</span>");
            StringAssert.Contains(procedure, "data-result-min=\"4.9\"");
            StringAssert.Contains(procedure, "Compare the asset label with the work order.");
            Assert.IsFalse(procedure.Contains("{% INCLUDE", StringComparison.Ordinal));
            Assert.IsFalse(index.Contains("{%", StringComparison.Ordinal));
            Assert.IsFalse(procedure.Contains("{%", StringComparison.Ordinal));
            CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(root, "HtmlKit", "site.js")),
                File.ReadAllBytes(Path.Combine(output, "assets", "site.js")));
            CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(root, "HtmlKit", "site.css")),
                File.ReadAllBytes(Path.Combine(output, "assets", "site.css")));
            Assert.IsTrue(File.Exists(Path.Combine(output, "notes.md")));
            Assert.IsFalse(File.Exists(Path.Combine(output, "index.md")));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Builds both tutorial procedures and checks the component call graph and local links.
    /// </summary>
    [TestMethod]
    public void HtmlSiteTutorialCoversKitAndLocalTargets()
    {
        var directory = CreateTestDirectory();
        try
        {
            var root = FindRepositoryRoot();
            var example = Path.Combine(root, "Examples", "HtmlSite");
            var output = Path.Combine(directory, "site");
            var result = RunCliFromDirectory(directory, "build", Path.Combine(example, "manifest.json"), "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);

            var library = File.ReadAllText(Path.Combine(root, "HtmlKit", "components.html"));
            var definitions = Regex.Matches(library, @"\{% DEFINE ""([^""]+)""[^%]*%\}(.*?)\{% ENDDEFINE %\}", RegexOptions.Singleline)
                .Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
            var callPattern = @"\{% CALL ""([^""]+)""";
            var pending = new Queue<string>(
                new[] { "index.html", "procedure.html" }
                    .SelectMany(file => Regex.Matches(File.ReadAllText(Path.Combine(example, file)), callPattern).Cast<Match>())
                    .Select(m => m.Groups[1].Value));
            var reached = new HashSet<string>();
            while (pending.Count > 0)
            {
                var name = pending.Dequeue();
                Assert.IsTrue(definitions.ContainsKey(name), $"Unknown definition: {name}");
                if (!reached.Add(name)) continue;
                foreach (Match call in Regex.Matches(definitions[name], callPattern))
                    pending.Enqueue(call.Groups[1].Value);
            }
            CollectionAssert.AreEquivalent(definitions.Keys.ToArray(), reached.ToArray(), "The example must exercise every kit definition, including helpers.");

            var pages = new[] { "index.html", Path.Combine("procedures", "inspection.html"), Path.Combine("procedures", "reference.html") };
            foreach (var page in pages)
            {
                var path = Path.Combine(output, page);
                var html = File.ReadAllText(path);
                StringAssert.Contains(html, "href=\"#main\"");
                StringAssert.Contains(html, "id=\"main\"");
                Assert.IsFalse(html.Contains("{%", StringComparison.Ordinal));
                var ids = Regex.Matches(html, @"\bid=""([^""]+)""").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
                Assert.AreEqual(ids.Length, ids.Distinct().Count(), $"Duplicate IDs in {page}");
                foreach (Match link in Regex.Matches(html, @"(?:href|src)=""([^""]+)"""))
                {
                    var target = System.Net.WebUtility.HtmlDecode(link.Groups[1].Value);
                    if (target.StartsWith("data:", StringComparison.Ordinal)) continue;
                    Assert.IsFalse(Uri.TryCreate(target, UriKind.Absolute, out _), $"External resource in {page}: {target}");
                    var parts = target.Split('#', 2);
                    var destination = parts[0].Length == 0 ? path : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, Uri.UnescapeDataString(parts[0]).Replace('/', Path.DirectorySeparatorChar)));
                    Assert.IsTrue(File.Exists(destination), $"Missing target in {page}: {target}");
                    if (parts.Length == 2 && parts[1].Length > 0)
                        StringAssert.Contains(File.ReadAllText(destination), $"id=\"{parts[1]}\"", $"Missing anchor in {page}: {target}");
                }
            }

            var inspection = File.ReadAllText(Path.Combine(output, pages[1]));
            var reference = File.ReadAllText(Path.Combine(output, pages[2]));
            var introduction = File.ReadAllText(Path.Combine(output, pages[0]));
            StringAssert.Contains(introduction, "href=\"procedures/inspection.html#inspection-title\"");
            StringAssert.Contains(introduction, "href=\"procedures/reference.html#reference-title\"");
            StringAssert.Contains(inspection, "href=\"../index.html#req-inspection\"");
            StringAssert.Contains(reference, "href=\"../index.html#req-reference\"");
            StringAssert.Contains(reference, "id=\"reference-title\"");
            Assert.AreEqual(2, Regex.Matches(reference, "data-procedure-step").Count);
            Assert.IsFalse(reference.Contains("data-procedure-step hidden", StringComparison.Ordinal));
            var css = File.ReadAllText(Path.Combine(output, "assets", "site.css"));
            StringAssert.Contains(css, "@media print");
            StringAssert.Contains(css, "[data-procedure-step][hidden] { display: list-item !important; }");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Reconstructs and builds the site from the tutorial's complete code blocks.
    /// </summary>
    [TestMethod]
    public void HtmlSiteTutorialBlocksRebuildExample()
    {
        var directory = CreateTestDirectory();
        try
        {
            var root = FindRepositoryRoot();
            var tutorial = File.ReadAllText(Path.Combine(root, "Docs", "html-site-tutorial.md")).Replace("\r\n", "\n");
            var example = Path.Combine(root, "Examples", "HtmlSite");
            var site = Path.Combine(directory, "Examples", "TutorialSite");
            var files = new[] { "manifest.json", "index.html", "pages/intro.html", "partials/site-intro.html",
                "pages/notes.md", "data.yaml", "procedure.html", "procedure.yaml", "reference.yaml" };
            // Rebuilding the tutorial's authored blocks is the behavior under test.
            foreach (var file in files)
            {
                var heading = $"Create `Examples/TutorialSite/{file}`:";
                var match = Regex.Match(tutorial, Regex.Escape(heading) + @"\s*```[^\n]*\n(.*?)\n```", RegexOptions.Singleline);
                Assert.IsTrue(match.Success, $"Missing tutorial block for {file}");
                var contents = match.Groups[1].Value + "\n";
                var original = File.ReadAllText(Path.Combine(example, file.Replace('/', Path.DirectorySeparatorChar))).Replace("\r\n", "\n");
                Assert.AreEqual(original.TrimEnd('\n'), contents.TrimEnd('\n'), $"Tutorial block differs from {file}");
                var path = Path.Combine(site, file.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, contents);
            }

            var kit = Path.Combine(directory, "HtmlKit");
            Directory.CreateDirectory(kit);
            foreach (var file in new[] { "components.html", "site.css", "site.js" })
                File.Copy(Path.Combine(root, "HtmlKit", file), Path.Combine(kit, file));
            var tutorialOutput = Path.Combine(directory, "tutorial-output");
            var exampleOutput = Path.Combine(directory, "example-output");
            var check = RunCliFromDirectory(directory, "check", "manifest", Path.Combine(site, "manifest.json"), "--output", tutorialOutput);
            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.IsFalse(Directory.Exists(tutorialOutput));
            var reconstructed = RunCliFromDirectory(directory, "build", Path.Combine(site, "manifest.json"), "--output", tutorialOutput);
            Assert.AreEqual(0, reconstructed.ExitCode, reconstructed.StandardError);
            var expected = RunCliFromDirectory(directory, "build", Path.Combine(example, "manifest.json"), "--output", exampleOutput);
            Assert.AreEqual(0, expected.ExitCode, expected.StandardError);
            foreach (var file in new[] { "index.html", "procedures/inspection.html", "procedures/reference.html", "notes.md", "assets/site.css", "assets/site.js" })
            {
                var relative = file.Replace('/', Path.DirectorySeparatorChar);
                Assert.AreEqual(File.ReadAllText(Path.Combine(exampleOutput, relative)).Replace("\r\n", "\n"),
                    File.ReadAllText(Path.Combine(tutorialOutput, relative)).Replace("\r\n", "\n"), $"Output differs for {file}");
            }
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Renders engineering components with explicit links, escaped values, and empty collections.
    /// </summary>
    [TestMethod]
    public void HtmlKitEngineeringComponentsEscapeValuesAndPreserveRelationships()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CliFixture("Kit", "engineering.json");
            var result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var html = File.ReadAllText(Path.Combine(directory, "published", "engineering.html"));
            StringAssert.Contains(html, "aria-labelledby=\"req&quot;x\"");
            StringAssert.Contains(html, "id=\"req&quot;x\">R&lt;1: A &amp; B</h3>");
            StringAssert.Contains(html, "<p>&lt;required&gt;</p>");
            StringAssert.Contains(html, "<th scope=\"col\">Requirement</th>");
            StringAssert.Contains(html, "href=\"#req&quot;x\">R&lt;1</a>");
            StringAssert.Contains(html, "href=\"test.html?a=1&amp;b=2\">Test &lt;1&gt;</a>");
            StringAssert.Contains(html, "<caption>Empty</caption>");
            Assert.AreEqual(2, html.Split("<th scope=\"row\">", StringSplitOptions.None).Length - 1);
            StringAssert.Contains(html, "<td>Not &amp; verified</td>");
            StringAssert.Contains(html, "href=\"evidence.html?x=1&amp;y=2\">Evidence &lt;draft&gt;</a>");
            StringAssert.Contains(html, "<dt>A&amp;B</dt>");
            StringAssert.Contains(html, "<dd>&lt;definition&gt;</dd>");
            StringAssert.Contains(html, "id=\"fig&quot;1\"");
            StringAssert.Contains(html, "src=\"image.svg?x=1&amp;y=2\" alt=\"&lt;setup&gt;\"");
            StringAssert.Contains(html, "<figcaption>Figure &amp; one</figcaption>");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Renders the kit definition repeatedly from manifest-supplied steps and escapes their content.
    /// </summary>
    [TestMethod]
    public void HtmlKitProcedureDefinitionsRenderManifestSteps()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CliFixture("Kit", "procedures.json");

            var result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var html = File.ReadAllText(Path.Combine(directory, "published", "procedures.html"));
            Assert.AreEqual(8, html.Split("data-procedure-step", StringSplitOptions.None).Length - 1);
            StringAssert.Contains(html, "Step 2: Inspect the setup");
            StringAssert.Contains(html, "name=\"setup-result\" value=\"fail\" data-result-choice");
            StringAssert.Contains(html, "data-result-timeout-seconds=\"120\"");
            StringAssert.Contains(html, "id=\"second-title\">Second &lt;inspection&gt;</h2>");
            StringAssert.Contains(html, "Step 1: Custom &lt;setup&gt;");
            StringAssert.Contains(html, "name=\"second-result\" value=\"fail\" data-result-choice");
            StringAssert.Contains(html, "name=\"second-reading\" data-result-reading");
            StringAssert.Contains(html, "name=\"ref&quot; autofocus=&quot;bad\"");
            Assert.IsFalse(html.Contains("{% CALL", StringComparison.Ordinal));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies independent kit components can be ordered by the calling page and encode their values.
    /// </summary>
    [TestMethod]
    public void HtmlKitComponentsRespectCallerOrderAndEscapeValues()
    {
        var directory = CreateTestDirectory();
        try
        {
            var template = CliFixture("Kit", "html-order.html");

            var output = Path.Combine(directory, "result.html");
            var result = RunCliFromDirectory(directory, template, "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var html = File.ReadAllText(output);
            var firstSkip = html.IndexOf("skip-link", StringComparison.Ordinal);
            var firstTitle = html.IndexOf("<title>A &lt; B</title>", StringComparison.Ordinal);
            var assets = html.IndexOf("href=\"a&amp;b.css\"", StringComparison.Ordinal);
            var secondTitle = html.IndexOf("<title>Again</title>", StringComparison.Ordinal);
            var secondSkip = html.LastIndexOf("skip-link", StringComparison.Ordinal);
            Assert.IsTrue(firstSkip >= 0 && firstSkip < firstTitle && firstTitle < assets &&
                assets < secondTitle && secondTitle < secondSkip);
            StringAssert.Contains(html, "src=\"s&quot;x.js\"");
            Assert.IsFalse(html.Contains("{%", StringComparison.Ordinal));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies the Markdown manifest imports the kit and renders its YAML data.
    /// </summary>
    [TestMethod]
    public void MarkdownKitExampleBuildsFromYaml()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = Path.Combine(FindRepositoryRoot(), "Examples", "MarkdownKit", "manifest.json");
            var result = RunCliFromDirectory(directory, "build", manifest, "--output", "published");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var markdown = File.ReadAllText(Path.Combine(directory, "published", "procedure.md"));
            StringAssert.Contains(markdown, "# Pressure sensor inspection");
            StringAssert.Contains(markdown, "**Document ID:** ENG\\-017");
            StringAssert.Contains(markdown, "> **Caution:** Isolate");
            StringAssert.Contains(markdown, "[Equipment guide](<https\\:\\/\\/example\\.com\\/guides\\/sensor \\(rev 2\\)>)");
            StringAssert.Contains(markdown, "sensor --check");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies text and destinations remain in their intended Markdown contexts.
    /// </summary>
    [TestMethod]
    public void MarkdownKitEscapesTextAndLinkDestinations()
    {
        var directory = CreateTestDirectory();
        try
        {
            var template = CliFixture("Kit", "markdown-escapes.md");
            var data = CliFixture("Kit", "markdown-escapes.json");
            var output = Path.Combine(directory, "output.md");
            var result = RunCliFromDirectory(directory, template, "--data", data, "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var markdown = File.ReadAllText(output);
            var escaped = "    1\\. \\[x\\]\\(bad\\) &lt;tag&gt; &amp; \\*";
            StringAssert.Contains(markdown, "# " + escaped);
            StringAssert.Contains(markdown, "**Document ID:** " + escaped);
            StringAssert.Contains(markdown, "## " + escaped);
            StringAssert.Contains(markdown, "> **Note:** " + escaped);
            StringAssert.Contains(markdown, "> **Caution:** " + escaped);
            StringAssert.Contains(markdown, "[" + escaped + "](<a b\\/\\(x\\)&lt;y&gt;&amp;z\\\\q>)");
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies arbitrary backtick runs and line endings cannot close a code fence.
    /// </summary>
    [TestMethod]
    [DataRow("fence-empty.json", "")]
    [DataRow("fence-ticks.json", "```")]
    [DataRow("fence-lines.json", "line\n``````\nlast")]
    [DataRow("fence-crlf.json", "line\r\n```\r\n")]
    [DataRow("fence-cr.json", "line\r")]
    public void MarkdownKitCodeFenceContainsLiteralInput(string fileName, string code)
    {
        var directory = CreateTestDirectory();
        try
        {
            var template = CliFixture("Kit", "markdown-code.md");
            var data = CliFixture("Kit", fileName);
            var output = Path.Combine(directory, "output.md");
            var result = RunCliFromDirectory(directory, template, "--data", data, "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var markdown = File.ReadAllText(output).Replace("\r\n", "\n");
            var fence = new string('`', code.Length + 3);
            var expected = (fence + "\n" + code +
                (code.Length == 0 || code.EndsWith("\n", StringComparison.Ordinal) || code.EndsWith("\r", StringComparison.Ordinal) ? "" : "\n") +
                fence + "\n").Replace("\r\n", "\n");
            StringAssert.Contains(markdown, expected);
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Verifies single-line fields and required code fail visibly on invalid input.
    /// </summary>
    [TestMethod]
    public void MarkdownKitRejectsInvalidInputs()
    {
        var directory = CreateTestDirectory();
        try
        {
            var data = CliFixture("Kit", "invalid-line.json");
            var output = Path.Combine(directory, "output.md");
            foreach (var fileName in new[]
            {
                "invalid-title.md",
                "invalid-document-id.md",
                "invalid-section.md",
                "invalid-note.md",
                "invalid-caution.md",
                "invalid-link-label.md",
                "invalid-link-destination.md"
            })
            {
                var template = CliFixture("Kit", fileName);
                var result = RunCliFromDirectory(directory, template, "--data", data, "--output", output);
                Assert.AreEqual(1, result.ExitCode, result.StandardError);
                StringAssert.Contains(result.StandardError, "control or line separator");
            }

            var nullResult = RunCliFromDirectory(directory, CliFixture("Kit", "invalid-code.md"),
                "--data", CliFixture("Kit", "invalid-null.json"), "--output", output);
            Assert.AreEqual(1, nullResult.ExitCode, nullResult.StandardError);
        }
        finally { DeleteTestDirectory(directory); }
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
            var manifestPath = CliFixture("BuildWritesToTheOutputDirectoryPassedOnTheCommandLine", "manifest.json");
            var result = RunCliFromDirectory(directory, "build", manifestPath, "--output", "custom-output");

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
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
            var manifestPath = CliFixture("BuildAcceptsOutputOptionBeforeManifestArgument", "manifest.json");
            var result = RunCliFromDirectory(directory, "build", "--output", "custom-output", manifestPath);

            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsTrue(File.Exists(Path.Combine(directory, "custom-output", "first.md")));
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
            var manifestPath = CliFixture("BuildDoesNotWriteAnyOutputWhenARenderFails", "manifest.json");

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
    /// Ensures a failed rebuild preserves existing published documents and does not create new ones.
    /// </summary>
    [TestMethod]
    public void FailedRebuildPreservesExistingPublishedDocuments()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture("FailedRebuildPreservesExistingPublishedDocuments", "manifest.json");
            var published = Path.Combine(directory, "published");
            Directory.CreateDirectory(published);
            var existing = Path.Combine(published, "first.md");
            File.WriteAllText(existing, "Previous approved document");

            var result = RunManifestBuild(directory, manifest);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing");
            Assert.AreEqual("Previous approved document", File.ReadAllText(existing));
            Assert.IsFalse(File.Exists(Path.Combine(published, "second.md")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies check cannot guarantee a later filesystem write will succeed.
    /// </summary>
    [TestMethod]
    public void BuildReportsAnUnwritableOutputAfterSuccessfulCheck()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture("BuildReportsAnUnwritableOutputAfterSuccessfulCheck", "manifest.json");
            var outputDirectory = Path.Combine(directory, "published");
            Directory.CreateDirectory(Path.Combine(outputDirectory, "page.md"));

            var check = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", outputDirectory);
            var build = RunManifestBuild(directory, manifest);

            Assert.AreEqual(0, check.ExitCode, check.StandardError);
            Assert.AreEqual(1, build.ExitCode);
            StringAssert.Contains(build.StandardError, "page.md");
            Assert.IsFalse(build.StandardOutput.Contains("Built manifest", StringComparison.Ordinal));
            Assert.IsTrue(Directory.Exists(Path.Combine(outputDirectory, "page.md")));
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
            var manifestPath = CliFixture("BuildRejectsDuplicateOutputPaths", "manifest.json");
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
            var manifestPath = CliFixture("BuildRejectsOutputPathsThatConflictAsFileAndDirectory", "manifest.json");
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
            var manifestPath = CliFixture("BinaryAsset", "manifest.json");
            var originalBytes = new byte[] { 0, 1, 0x7f, 0x80, 0xff };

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
            var manifestPath = CliFixture("FileProtection", "unsafe.json");
            var result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "must stay inside the output directory");
            Assert.IsFalse(File.Exists(Path.Combine(directory, "outside.txt")));

            manifestPath = CliFixture("FileProtection", "collision.json");
            result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Duplicate output path");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            CopyMutableScenario("FileProtection", directory);
            manifestPath = Path.Combine(directory, "protection.json");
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
            var manifestPath = CliFixture("ManifestValidation", "files-wrong-type.json");
            var outputDirectory = Path.Combine(directory, "published");

            var result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "property 'files' must be an array");

            manifestPath = CliFixture("ManifestValidation", "files-unknown.json");
            result = RunManifestBuild(directory, manifestPath);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Unrecognized manifest file at position 0 property 'unknown'");

            manifestPath = CliFixture("ManifestValidation", "files-missing.json");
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
            CopyMutableScenario("IncludeProtection", directory);
            var manifestPath = Path.Combine(directory, "manifest.json");
            var templateDirectory = Path.Combine(directory, "Templates");
            var includePath = Path.Combine(templateDirectory, "partials", "nested", "deeper.md");
            var parentIncludePath = Path.Combine(templateDirectory, "partials", "shared.md");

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
            var manifestPath = CliFixture("ManifestValidation", "missing-data.json");

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "Data file for manifest document at position 0 was not found");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifestPath = CliFixture("ManifestValidation", "missing-template.json");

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
            var manifestPath = CliFixture("ManifestValidation", "malformed.json");

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "contains invalid JSON or a value with the wrong type");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifestPath = CliFixture("ManifestValidation", "missing-data-property.json");

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "property 'data' must be a non-empty string");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifestPath = CliFixture("ManifestValidation", "numeric-data.json");

            result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "contains invalid JSON or a value with the wrong type");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifestPath = CliFixture("ManifestValidation", "null-document.json");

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
            var manifestPath = CliFixture("ManifestValidation", "unknown-property.json");

            var result = RunManifestBuild(directory, manifestPath);

            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "extra");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            manifestPath = CliFixture("ManifestValidation", "duplicate-property.json");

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
            var manifestPath = CliFixture("BuildRejectsOutputPathsOutsideTheManifestOutputDirectory", "manifest.json");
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
            var manifest = CliFixture("ImportsAndParameters", "manifest.json");
            var result = RunManifestBuild(directory, manifest);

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
            var manifestPath = CliFixture("ManifestValidation", "nonobject-parameters.json");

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
    [DataRow("imports-null.json", "array")]
    [DataRow("imports-string.json", "array")]
    [DataRow("imports-number.json", "non-empty string")]
    [DataRow("imports-empty.json", "non-empty string")]
    public void BuildRejectsInvalidDefinitionImportArrays(string fileName, string error)
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifestPath = CliFixture("ManifestValidation", fileName);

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
            CopyMutableScenario("DefinitionProtection", directory);
            var manifestPath = Path.Combine(directory, "manifest.json");
            var definitionPath = Path.Combine(directory, "Definitions", "common.md");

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
                "--data", Path.Combine(source, "data.yaml"), "--output", output);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            var html = File.ReadAllText(output);
            StringAssert.Contains(html, "<h1>Offline documentation</h1>");
            StringAssert.Contains(html, "rendered from an HTML template");
            StringAssert.Contains(html, "HTML template and YAML data");
            StringAssert.Contains(html, "<title>Offline documentation</title>");
            StringAssert.Contains(html, "<style>body { max-width: 48rem;");
            Assert.IsFalse(html.Contains("<script", StringComparison.Ordinal));
            Assert.IsFalse(html.Contains("<link", StringComparison.Ordinal));
            Assert.IsFalse(html.Contains("{%", StringComparison.Ordinal));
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
            CopyMutableScenario("HtmlManifestProtection", directory);
            var path = Path.Combine(directory, "manifest.html");
            var original = File.ReadAllText(path);
            var result = RunCliFromDirectory(directory, "build", path, "--output", directory);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "manifest source files");
            Assert.AreEqual(original, File.ReadAllText(path));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Rejects case-only collisions between outputs and output directories.
    /// </summary>
    [TestMethod]
    [DataRow("guide.json", "Duplicate output path")]
    [DataRow("index.json", "Duplicate output path")]
    [DataRow("folder.json", "overlap as files and directories")]
    public void HtmlManifestRejectsCaseOnlyOutputCollisions(string fileName, string error)
    {
        var directory = CreateTestDirectory();
        try
        {
            var path = CliFixture("HtmlCaseCollisions", fileName);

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
            CopyMutableScenario("HtmlIncludeProtection", directory);
            var path = Path.Combine(directory, "manifest.json");
            var partialDirectory = Path.Combine(directory, "parts");
            var partial = Path.Combine(partialDirectory, "fragment.html");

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
            CopyMutableScenario("HtmlCheckMutation", directory);
            var manifest = Path.Combine(directory, "manifest.json");
            var partial = Path.Combine(directory, "partial.html");
            var output = Path.Combine(directory, "published");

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

            var source = CliFixture("CheckedTemplate", "page.txt");
            var sourceDirectory = Path.GetDirectoryName(source)!;
            result = RunCliFromDirectory(sourceDirectory, "check", "template", "page.txt");
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.IsFalse(File.Exists(Path.Combine(sourceDirectory, "page-rendered.txt")));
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
            var template = CliFixture(Path.Combine("CheckTemplateFailures", "missing"), "page.txt");
            var output = Path.Combine(directory, "out", "page.txt");
            var result = RunCliFromDirectory(directory, "check", "template", template, "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "out")));

            template = CliFixture(Path.Combine("CheckTemplateFailures", "include"), "page.txt");
            result = RunCliFromDirectory(directory, "check", "template", template, "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing.md");

            template = CliFixture(Path.Combine("CheckTemplateFailures", "circular"), "page.txt");
            result = RunCliFromDirectory(directory, "check", "template", template, "--output", output);
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError.ToLowerInvariant(), "circular");

            template = CliFixture(Path.Combine("CheckTemplateFailures", "body"), "page.txt");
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
            var manifestPath = CliFixture("CheckImports", "manifest.json");

            var outputDirectory = Path.Combine(directory, "published");
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(Path.Combine(outputDirectory, "page.md"), "keep page");
            File.WriteAllText(Path.Combine(outputDirectory, "index.md"), "keep index");
            var result = RunCliFromDirectory(directory, "check", "manifest", "--output", "published", manifestPath);
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            StringAssert.Contains(result.StandardOutput, "Checked manifest");
            Assert.AreEqual("keep page", File.ReadAllText(Path.Combine(outputDirectory, "page.md")));
            Assert.AreEqual("keep index", File.ReadAllText(Path.Combine(outputDirectory, "index.md")));

            result = RunCliFromDirectory(directory, "check", "manifest", manifestPath, "--output", "absent");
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
    [DataRow("duplicate", "Duplicate output path")]
    [DataRow("overlap", "overlap as files and directories")]
    [DataRow("outside", "must stay inside")]
    public void CheckManifestRejectsOutputConflicts(string scenario, string error)
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CliFixture(Path.Combine("CheckManifestConflicts", scenario), "manifest.json");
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
            var manifest = CliFixture("CheckDependency", "failure.json");
            var result = RunCliFromDirectory(directory, "check", "manifest", manifest, "--output", "published");
            Assert.AreEqual(1, result.ExitCode);
            StringAssert.Contains(result.StandardError, "missing");
            StringAssert.Contains(result.StandardError, "document at position 1");
            Assert.IsFalse(Directory.Exists(Path.Combine(directory, "published")));

            CopyMutableScenario("CheckDependency", directory);
            manifest = Path.Combine(directory, "manifest.json");
            var dependency = Path.Combine(directory, "Templates", "partial.md");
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

            var fixtureDirectory = Path.GetDirectoryName(CliFixture("LegacyCommand", "check"))!;
            result = RunCliFromDirectory(fixtureDirectory, "check", "--output", Path.Combine(directory, "legacy.txt"));
            Assert.AreEqual(0, result.ExitCode, result.StandardError);
            Assert.AreEqual("legacy", File.ReadAllText(Path.Combine(directory, "legacy.txt")));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    /// <summary>
    /// Verifies generated documentation and its checked-in screenshot references.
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
    /// Rejects missing or invalid screenshots and stale generated text.
    /// </summary>
    [TestMethod]
    public void DocumentationComparisonChecksScreenshotReferencesAndGeneratedText()
    {
        var directory = CreateTestDirectory();
        try
        {
            var checkedIn = Path.Combine(directory, "checked-in");
            var generated = Path.Combine(directory, "generated");
            var images = Path.Combine(checkedIn, "images", "html-kit");
            // The comparison deliberately mutates both trees to exercise successive failure states.
            CopyMutableScenario("DocumentationComparison", directory);
            Directory.CreateDirectory(images);
            var text = "![Example](images/html-kit/example.png)";
            var image = Path.Combine(images, "example.png");

            Assert.ThrowsExactly<AssertFailedException>(() => AssertDirectoriesMatch(checkedIn, generated));
            File.WriteAllBytes(image, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            AssertDirectoriesMatch(checkedIn, generated);
            File.WriteAllBytes(image, new byte[] { 1, 2, 3 });
            Assert.ThrowsExactly<AssertFailedException>(() => AssertDirectoriesMatch(checkedIn, generated));
            File.WriteAllBytes(image, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            File.WriteAllText(Path.Combine(generated, "example.md"), "stale");
            Assert.ThrowsExactly<AssertFailedException>(() => AssertDirectoriesMatch(checkedIn, generated));
            File.WriteAllText(Path.Combine(generated, "example.md"), text);
            File.WriteAllBytes(Path.Combine(images, "unreferenced.png"), new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            Assert.ThrowsExactly<AssertFailedException>(() => AssertDirectoriesMatch(checkedIn, generated));
            File.Delete(Path.Combine(images, "unreferenced.png"));
            var checkedInImage = Path.Combine(checkedIn, "generated.png");
            var generatedImage = Path.Combine(generated, "generated.png");
            File.WriteAllBytes(checkedInImage, new byte[] { 137, 0 });
            File.WriteAllBytes(generatedImage, new byte[] { 137, 0 });
            AssertDirectoriesMatch(checkedIn, generated);
            File.WriteAllBytes(generatedImage, new byte[] { 138, 0 });
            Assert.ThrowsExactly<AssertFailedException>(() => AssertDirectoriesMatch(checkedIn, generated));
        }
        finally { DeleteTestDirectory(directory); }
    }

    /// <summary>
    /// Runs the CLI with the system temporary directory as its working directory.
    /// </summary>
    private static CliResult RunCli(params string[] arguments) => RunCliFromDirectory(Path.GetTempPath(), arguments);

    /// <summary>
    /// Compares generated files byte-for-byte and validates separately maintained screenshots.
    /// </summary>
    private static void AssertDirectoriesMatch(string expectedDirectory, string actualDirectory)
    {
        var expectedFiles = Directory.GetFiles(expectedDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(expectedDirectory, path))
            .Where(path => !path.Replace('\\', '/').StartsWith("images/html-kit/", StringComparison.Ordinal))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        var actualFiles = Directory.GetFiles(actualDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(actualDirectory, path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.AreEqual(expectedFiles, actualFiles, "Generated documentation file sets differ.");
        foreach (var relativePath in expectedFiles)
        {
            CollectionAssert.AreEqual(
                File.ReadAllBytes(Path.Combine(expectedDirectory, relativePath)),
                File.ReadAllBytes(Path.Combine(actualDirectory, relativePath)),
                $"Generated documentation differs for '{relativePath}'.");
        }

        var imageDirectory = Path.Combine(expectedDirectory, "images", "html-kit");
        var images = Directory.GetFiles(imageDirectory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(expectedDirectory, path).Replace('\\', '/'))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        var references = expectedFiles
            .Where(path => path.EndsWith(".md", StringComparison.Ordinal))
            .SelectMany(path => Regex.Matches(
                File.ReadAllText(Path.Combine(expectedDirectory, path)),
                @"!\[[^\]]*\]\((images/html-kit/[^)]+)\)").Cast<Match>())
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        CollectionAssert.AreEqual(references, images, "Screenshot references and files differ.");
        var signature = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
        foreach (var image in images)
        {
            Assert.IsTrue(Regex.IsMatch(image, @"\Aimages/html-kit/[a-z0-9-]+\.png\z"), $"Invalid screenshot path: {image}");
            var bytes = File.ReadAllBytes(Path.Combine(expectedDirectory, image.Replace('/', Path.DirectorySeparatorChar)));
            Assert.IsTrue(bytes.Length >= signature.Length && bytes.Take(signature.Length).SequenceEqual(signature),
                $"Invalid PNG screenshot: {image}");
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

    /// <summary>Resolves an immutable CLI scenario input.</summary>
    private static string CliFixture(string scenario, string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "Templates", "Cli", "Scenarios", scenario, fileName);

    /// <summary>
    /// Isolates fixtures for tests that deliberately mutate or attempt to overwrite sources.
    /// </summary>
    private static void CopyMutableScenario(string scenario, string directory)
    {
        var source = Path.GetDirectoryName(CliFixture(scenario, "manifest.json"))!;
        foreach (var path in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(directory, Path.GetRelativePath(source, path));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(path, destination);
        }
    }

    /// <summary>
    /// Captures the exit code and standard streams from one CLI process.
    /// </summary>
    private sealed record CliResult(int ExitCode, string StandardOutput, string StandardError);
}
