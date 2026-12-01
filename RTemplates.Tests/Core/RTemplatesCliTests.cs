using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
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
            var templatePath = Path.Combine(directory, "yaml.txt");
            var dataPath = Path.Combine(directory, "data.yml");
            var outputPath = Path.Combine(directory, "yaml-output.txt");
            File.WriteAllText(templatePath,
                "{{ person[\"name\"] }}|{{ steps[0] }}|{{ records[0][\"name\"] }}|" +
                "{% IF active %}enabled{% ELSE %}disabled{% ENDIF %}|" +
                "{% EMIT FORMAT \"N2\" VALUE amount %}");
            File.WriteAllText(dataPath,
                "person:\n  name: \"Ada Lovelace\"\nsteps:\n  - build\n  - ship\n" +
                "records:\n  - name: compile\n    complete: true\nactive: true\namount: 12.5\n");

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
            var template = Path.Combine(directory, "entry.txt");
            var data = Path.Combine(directory, "data.yml");
            var output = Path.Combine(directory, "output.txt");
            File.WriteAllText(template, "{{ section[\"text\"] }}|{{ steps[0] }}|{{ steps[1][\"note\"] }}|{{ quoted }}|{{ after }}");
            File.WriteAllText(data,
                "section:\r\n  text: >-\r\n    first\r\n    second\r\n" +
                "steps:\r\n  - |-\r\n    one\r\n    two\r\n  - note: |2-\r\n      café: # intact\r\n" +
                "quoted: \"a: # b\" # comment\r\nafter: 'it''s: # fine'\r\n");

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
            var template = Path.Combine(directory, "entry.txt");
            var json = Path.Combine(directory, "data.json");
            var yaml = Path.Combine(directory, "data.yaml");
            File.WriteAllText(template,
                "{{ title }}|{% IF active %}active{% ELSE %}inactive{% ENDIF %}|" +
                "{% FOREACH step IN steps %}{{ step[\"name\"] }}:{% EMIT FORMAT \"N2\" VALUE step[\"limit\"] %};{% ENDFOREACH %}|" +
                "{{ large }}|{{ text }}");
            File.WriteAllText(json,
                "{\"title\":\"Calibration\",\"active\":true,\"steps\":[{\"name\":\"voltage\",\"limit\":12.5},{\"name\":\"current\",\"limit\":0.25}],\"large\":2147483648,\"text\":\"007\"}");
            File.WriteAllText(yaml,
                "title: Calibration\nactive: true\nsteps:\n  - name: voltage\n    limit: 12.5\n  - name: current\n    limit: 0.25\nlarge: 2147483648\ntext: \"007\"\n");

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
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("{{ person[\"name\"] }}|{{ steps[1] }}", "page.md"));
            File.WriteAllText(Path.Combine(directory, "Data", "content.yaml"),
                "person:\n  name: Grace\nsteps:\n  - draft\n  - >-\n    publish\n    safely\n");
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            manifest["documents"]![0]!["data"] = "Data/content.yaml";
            File.WriteAllText(manifestPath, manifest.ToJsonString());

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
            var json = CreateManifest(directory, new ManifestEntry(
                "{% CALL \"global\" %}|{% CALL \"local\" %}|{{ title }}|{{ nested[\"name\"] }}|{{ values[0] }}", "page.txt"));
            File.WriteAllText(Path.Combine(directory, "global.md"), "{% DEFINE \"global\" %}global{% ENDDEFINE %}");
            File.WriteAllText(Path.Combine(directory, "local.md"), "{% DEFINE \"local\" %}local{% ENDDEFINE %}");
            File.WriteAllText(Path.Combine(directory, "Data", "0.json"), "{\"title\":\"original\",\"nested\":{\"name\":\"original\"},\"values\":[\"original\"]}");
            var bytes = new byte[] { 0, 128, 255 };
            File.WriteAllBytes(Path.Combine(directory, "asset.bin"), bytes);
            File.WriteAllText(json, "{\"imports\":[\"global.md\"],\"files\":[{\"source\":\"asset.bin\",\"output\":\"assets/asset.bin\"}],\"documents\":[{\"template\":\"Templates/0.md\",\"data\":\"Data/0.json\",\"output\":\"page.txt\",\"imports\":[\"local.md\"],\"parameters\":{\"title\":\"replacement\",\"nested\":{\"name\":\"new\"},\"values\":[\"first\"],\"empty\":{}}}]}");
            var yaml = Path.Combine(directory, "manifest" + extension);
            File.WriteAllText(yaml,
                "imports:\n  - global.md\nfiles:\n  - source: asset.bin\n    output: assets/asset.bin\n" +
                "documents:\n  - template: Templates/0.md\n    data: Data/0.json\n    output: page.txt\n" +
                "    imports:\n      - local.md\n    parameters:\n      title: replacement\n      nested:\n        name: new\n      values:\n        - first\n      empty: {}\n");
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
    [DataRow("documents:\n  - template: x\n    template: y\n", "Duplicate mapping key")]
    [DataRow("documents: [one, two]\n", "Flow collections")]
    [DataRow("- item\n", "top-level YAML value")]
    [DataRow("{}\n", "missing the required 'documents'")]
    [DataRow("documents: []\n", "at least one document")]
    [DataRow("documents:\n  - template: 42\n    data: Data/0.json\n    output: page.txt\n", "wrong type")]
    [DataRow("documents:\n  - template: Templates/0.md\n    data: Data/0.json\n    output: page.txt\n    extra: true\n", "Unrecognized manifest document property")]
    [DataRow("documents:\n  - template: Templates/0.md\n    data: Data/0.json\n    output: ../outside.txt\n", "must stay inside")]
    [DataRow("documents:\n  - template: Templates/0.md\n    data: Data/0.json\n    output: page.txt\nfiles:\n  - source: Data/0.json\n    output: page.txt\n", "Duplicate output path")]
    [DataRow("documents:\n  - template: Templates/0.md\n    data: Data/0.json\n    output: page.txt\n    parameters: []\n", "parameters")]
    public void YamlManifestRejectsInvalidInputWithoutPublishing(string contents, string expected)
    {
        var directory = CreateTestDirectory();
        try
        {
            CreateManifest(directory, new ManifestEntry("Document", "page.txt"));
            var manifest = Path.Combine(directory, "manifest.yaml");
            File.WriteAllText(manifest, contents);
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
            var manifest = Path.Combine(directory, "bad.yml");
            File.WriteAllText(manifest, "documents:\n  - template: one\n    template: two\n");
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
            var templatePath = Path.Combine(directory, "empty.txt");
            var dataPath = Path.Combine(directory, "empty.yaml");
            var outputPath = Path.Combine(directory, "result.txt");
            File.WriteAllText(templatePath,
                "start{% FOREACH item IN nested[\"items\"] %}unexpected{% ENDFOREACH %}|" +
                "{% FOREACH item IN lists[0] %}unexpected{% ENDFOREACH %}|" +
                "{% FOREACH item IN words %}{{ item }}{% ENDFOREACH %}end");
            File.WriteAllText(dataPath, "nested:\n  items: []\nlists:\n  - []\nwords:\n  - hello\n  - world\n");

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
            var dataPath = Path.Combine(directory, "malformed.yaml");
            File.WriteAllText(dataPath, "name: Ada\n  extra: wrong\n");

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
            var dataPath = Path.Combine(directory, "data.txt");
            File.WriteAllText(dataPath, "{}");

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
            var manifest = CreateManifest(directory,
                new ManifestEntry("# Markdown\n\n<script>x & y</script>\n", "nested/page.html"),
                new ManifestEntry("<h1>HTML & text</h1>\n", "page.md"),
                new ManifestEntry("  plain text\n\n", "page.bin"));
            File.Move(Path.Combine(directory, "Templates", "1.md"), Path.Combine(directory, "Templates", "1.html"));
            var definition = JsonNode.Parse(File.ReadAllText(manifest))!;
            definition["documents"]![1]!["template"] = "Templates/1.html";
            File.WriteAllText(manifest, definition.ToJsonString());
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
            var manifest = CreateManifest(directory,
                new ManifestEntry("# Index", "index.md"),
                new ManifestEntry("<title>Index</title>", "index.html"));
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
            var path = CreateManifest(directory, new ManifestEntry("text", "page.html"));
            foreach (var value in new string?[] { "markdown", "html", "markdown-to-html", null })
            {
                var manifest = JsonNode.Parse(File.ReadAllText(path))!;
                manifest["documents"]![0]!["format"] = value;
                File.WriteAllText(path, manifest.ToJsonString());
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
            var root = FindRepositoryRoot();
            var template = Path.Combine(directory, "engineering.html");
            File.WriteAllText(template,
                "{% CALL \"html_requirement\" WITH requirement %}" +
                "{% CALL \"html_traceability\" WITH \"Trace & links\" AS caption, links %}" +
                "{% CALL \"html_traceability\" WITH \"Empty\" AS caption, empty AS links %}" +
                "{% CALL \"html_verification_summary\" WITH \"Summary\" AS caption, results %}" +
                "{% CALL \"html_glossary\" WITH entries %}" +
                "{% CALL \"html_figure\" WITH figure %}");
            var parameters = JsonNode.Parse("""
                {
                  "requirement": {"id":"req\"x","identifier":"R<1","title":"A & B","statement":"<required>"},
                  "links":[{"requirementHref":"#req\"x","requirementLabel":"R<1","testHref":"test.html?a=1&b=2","testLabel":"Test <1>"}],
                  "empty":[],
                  "results":[{"item":"R<1","result":"Not & verified","evidenceHref":"evidence.html?x=1&y=2","evidenceLabel":"Evidence <draft>"}],
                  "entries":[{"term":"A&B","definition":"<definition>"}],
                  "figure":{"id":"fig\"1","src":"image.svg?x=1&y=2","alt":"<setup>","caption":"Figure & one"}
                }
                """)!.AsObject();
            var manifest = new JsonObject
            {
                ["documents"] = new JsonArray(new JsonObject
                {
                    ["template"] = template,
                    ["data"] = Path.Combine(root, "RTemplates.Tests", "Templates", "Cli", "EmptyData.json"),
                    ["imports"] = new JsonArray(Path.Combine(root, "HtmlKit", "components.html")),
                    ["parameters"] = parameters,
                    ["output"] = "engineering.html"
                })
            };
            var manifestPath = Path.Combine(directory, "manifest.json");
            File.WriteAllText(manifestPath, manifest.ToJsonString());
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
            var root = FindRepositoryRoot();
            var first = JsonNode.Parse(
                "{\"id\":\"inspection-title\",\"title\":\"Inspection\",\"instructions\":\"Follow each step.\",\"steps\":[" +
                "{\"kind\":\"text\",\"title\":\"Identify\",\"description\":\"Identify it.\",\"details\":[],\"fieldLabel\":\"Asset\",\"fieldName\":\"asset\",\"confirmation\":\"Confirmed\"}," +
                "{\"kind\":\"manual\",\"title\":\"Inspect the setup\",\"description\":\"Inspect it.\",\"details\":[],\"expected\":\"Intact\",\"resultLabel\":\"Result\",\"resultName\":\"setup-result\",\"confirmation\":\"Confirmed\"}," +
                "{\"kind\":\"file-regex\",\"title\":\"Verify report\",\"description\":\"Verify it.\",\"details\":[],\"fileLabel\":\"Report\",\"fileName\":\"report\",\"pattern\":\"^STATUS:\\\\s*PASS$\",\"flags\":\"im\",\"timeoutSeconds\":120,\"confirmation\":\"Confirmed\"}," +
                "{\"kind\":\"numeric\",\"title\":\"Reading\",\"description\":\"Read it.\",\"details\":[],\"min\":\"4.9\",\"max\":\"5.1\",\"readingLabel\":\"Reading\",\"readingName\":\"reading\",\"notApplicableName\":\"reading-na\",\"notApplicableLabel\":\"Not applicable\",\"confirmation\":\"Confirmed\"}," +
                "{\"kind\":\"text\",\"title\":\"Disposition\",\"description\":\"Record it.\",\"details\":[],\"fieldLabel\":\"Reference\",\"fieldName\":\"disposition\",\"confirmation\":\"Confirmed\"}]}")!;
            var second = JsonNode.Parse(first.ToJsonString())!;
            second["id"] = "second-title";
            second["title"] = "Second <inspection>";
            var steps = second["steps"]!.AsArray();
            steps.RemoveAt(0);
            steps.RemoveAt(1);
            steps[0]!["title"] = "Custom <setup>";
            steps[0]!["resultName"] = "second-result";
            steps[1]!["readingName"] = "second-reading";
            steps[1]!["notApplicableName"] = "second-na";
            steps[2]!["fieldName"] = "ref\" autofocus=\"bad";

            var template = Path.Combine(directory, "two-procedures.html");
            File.WriteAllText(template,
                "{% CALL \"html_procedure\" WITH first AS procedure %}" +
                "{% CALL \"html_procedure\" WITH second AS procedure %}");
            var manifest = new JsonObject
            {
                ["documents"] = new JsonArray(new JsonObject
                {
                    ["template"] = template,
                    ["data"] = Path.Combine(root, "Examples", "HtmlSite", "data.yaml"),
                    ["imports"] = new JsonArray(Path.Combine(root, "HtmlKit", "components.html")),
                    ["parameters"] = new JsonObject { ["first"] = first, ["second"] = second },
                    ["output"] = "procedures.html"
                })
            };
            var manifestPath = Path.Combine(directory, "manifest.json");
            File.WriteAllText(manifestPath, manifest.ToJsonString());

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
            var root = FindRepositoryRoot();
            var template = Path.Combine(directory, "components.html");
            var library = Path.Combine(root, "HtmlKit", "components.html").Replace("\\", "/");
            File.WriteAllText(template,
                "{% IMPORT \"" + library + "\" %}" +
                "{% CALL \"html_skip_link\" %}|{% CALL \"html_metadata\" WITH \"A < B\" AS title %}|" +
                "{% CALL \"html_site_assets\" WITH \"a&b.css\" AS stylesheet, \"s\\\"x.js\" AS script %}|" +
                "{% CALL \"html_metadata\" WITH \"Again\" AS title %}{% CALL \"html_skip_link\" %}");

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
            var library = Path.Combine(FindRepositoryRoot(), "MarkdownKit", "components.md").Replace("\\", "/");
            var template = Path.Combine(directory, "page.md");
            File.WriteAllText(template,
                "{% IMPORT \"" + library + "\" %}" +
                "{% CALL \"markdown_title\" WITH title %}" +
                "{% CALL \"markdown_document_id\" WITH title AS document_id %}" +
                "{% CALL \"markdown_section\" WITH title %}" +
                "{% CALL \"markdown_note\" WITH title AS content %}" +
                "{% CALL \"markdown_caution\" WITH title AS content %}" +
                "Link: {% CALL \"markdown_link\" WITH title AS label, destination %}");
            var data = Path.Combine(directory, "data.json");
            File.WriteAllText(data, JsonSerializer.Serialize(new
            {
                title = "    1. [x](bad) <tag> & *",
                destination = "a b/(x)<y>&z\\q"
            }));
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
    [DataRow("")]
    [DataRow("```")]
    [DataRow("line\n``````\nlast")]
    [DataRow("line\r\n```\r\n")]
    [DataRow("line\r")]
    public void MarkdownKitCodeFenceContainsLiteralInput(string code)
    {
        var directory = CreateTestDirectory();
        try
        {
            var library = Path.Combine(FindRepositoryRoot(), "MarkdownKit", "components.md").Replace("\\", "/");
            var template = Path.Combine(directory, "page.md");
            File.WriteAllText(template, "{% IMPORT \"" + library + "\" %}{% CALL \"markdown_code_block\" WITH code %}");
            var data = Path.Combine(directory, "data.json");
            File.WriteAllText(data, JsonSerializer.Serialize(new { code }));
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
            var library = Path.Combine(FindRepositoryRoot(), "MarkdownKit", "components.md").Replace("\\", "/");
            var template = Path.Combine(directory, "page.md");
            var data = Path.Combine(directory, "data.json");
            var output = Path.Combine(directory, "output.md");
            foreach (var call in new[]
            {
                "{% CALL \"markdown_title\" WITH value AS title %}",
                "{% CALL \"markdown_document_id\" WITH value AS document_id %}",
                "{% CALL \"markdown_section\" WITH value AS title %}",
                "{% CALL \"markdown_note\" WITH value AS content %}",
                "{% CALL \"markdown_caution\" WITH value AS content %}",
                "{% CALL \"markdown_link\" WITH value AS label, \"safe\" AS destination %}",
                "{% CALL \"markdown_link\" WITH \"safe\" AS label, value AS destination %}"
            })
            {
                File.WriteAllText(template, "{% IMPORT \"" + library + "\" %}" + call);
                File.WriteAllText(data, JsonSerializer.Serialize(new { value = "bad\nline" }));
                var result = RunCliFromDirectory(directory, template, "--data", data, "--output", output);
                Assert.AreEqual(1, result.ExitCode, result.StandardError);
                StringAssert.Contains(result.StandardError, "control or line separator");
            }

            File.WriteAllText(template, "{% IMPORT \"" + library + "\" %}{% CALL \"markdown_code_block\" WITH value AS code %}");
            File.WriteAllText(data, "{\"value\":null}");
            var nullResult = RunCliFromDirectory(directory, template, "--data", data, "--output", output);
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
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "nested/first.md"));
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
            var manifestPath = CreateManifest(directory,
                new ManifestEntry("First", "first.md"));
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
    /// Ensures a failed rebuild preserves existing published documents and does not create new ones.
    /// </summary>
    [TestMethod]
    public void FailedRebuildPreservesExistingPublishedDocuments()
    {
        var directory = CreateTestDirectory();
        try
        {
            var manifest = CreateManifest(directory,
                new ManifestEntry("Replacement", "first.md"),
                new ManifestEntry("{{ missing }}", "second.md"));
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
            var manifest = CreateManifest(directory, new ManifestEntry("Document", "page.md"));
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
    /// Rejects case-only collisions between outputs and output directories.
    /// </summary>
    [TestMethod]
    [DataRow("guide.html", "GUIDE.html", "Duplicate output path")]
    [DataRow("INDEX.html", "index.HTML", "Duplicate output path")]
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
    /// Creates a mixed-output manifest with isolated source files.
    /// </summary>
    private static string CreateHtmlManifest(string directory)
    {
        File.WriteAllText(Path.Combine(directory, "page.html"), "<h1>HTML</h1>");
        File.WriteAllText(Path.Combine(directory, "page.md"), "# Markdown");
        File.WriteAllText(Path.Combine(directory, "data.json"), "{}");
        var manifest = new JsonObject
        {
            ["documents"] = new JsonArray
            {
                new JsonObject { ["template"] = "page.html", ["data"] = "data.json", ["output"] = "sub/A & B.html" },
                new JsonObject { ["template"] = "page.md", ["data"] = "data.json", ["output"] = "guide.html" },
                new JsonObject { ["template"] = "page.md", ["data"] = "data.json", ["output"] = "notes.md" }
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
            Directory.CreateDirectory(images);
            Directory.CreateDirectory(generated);
            var text = "![Example](images/html-kit/example.png)";
            File.WriteAllText(Path.Combine(checkedIn, "example.md"), text);
            File.WriteAllText(Path.Combine(generated, "example.md"), text);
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
