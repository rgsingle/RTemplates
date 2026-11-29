using RTemplates.Core;

namespace RTemplates.Tests.Core;

/// <summary>
/// Characterizes behavior that the object-oriented template pipeline must preserve.
/// </summary>
[TestClass]
public sealed class TemplateEngineCharacterizationTests
{
    /// <summary>
    /// Verifies mixed syntax, exact whitespace, nested scopes, and all primary statements.
    /// </summary>
    [TestMethod]
    public void MixedTemplateRetainsRenderingAndScopingBehavior()
    {
        var directory = CreateDirectory();
        try
        {
            Write(
                directory,
                "library.txt",
                "{% DEFINE \"label\" WITH value, suffix = \"!\" %}[{{ value }}{{ suffix }}]{% ENDDEFINE %}");
            Write(directory, "item.txt", "({{ name }})");
            var entry = Write(
                directory,
                "entry.txt",
                "{% IMPORT \"library.txt\" %}{# hidden #}Start\n" +
                "{% IF enabled %}{% FOR offset IN 2 %}{{ offset }}={% FOREACH name IN names INDEX position %}{% INCLUDE \"item.txt\" %}{% CALL \"label\" WITH name AS value, position + offset AS suffix %}{% ENDFOREACH %};\n" +
                "{% ENDFOR %}{% ELSE %}disabled{% ENDIF %}End");
            var context = new Dictionary<string, object?>
            {
                ["enabled"] = true,
                ["names"] = new[] { "A", "B" }
            };

            var rendered = new Template(entry).Render(context);

            Assert.AreEqual(
                "Start\n0=(A)[A0](B)[B1];\n1=(A)[A1](B)[B2];\nEnd",
                rendered.Replace("\r\n", "\n"));
            Assert.IsFalse(context.ContainsKey("offset"));
            Assert.IsFalse(context.ContainsKey("position"));
            Assert.IsFalse(context.ContainsKey("name"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that public dependency reporting covers nested includes and imported libraries.
    /// </summary>
    [TestMethod]
    public void IncludedFilesContainsTheCompleteDeduplicatedSourceGraph()
    {
        var directory = CreateDirectory();
        try
        {
            var library = Write(directory, "library.txt", "{% DEFINE \"safe\" %}safe{% ENDDEFINE %}");
            var child = Write(directory, "child.txt", "{% INCLUDE \"leaf.txt\" %}");
            var leaf = Write(directory, "leaf.txt", "leaf");
            var entry = Write(
                directory,
                "entry.txt",
                "{% IMPORT \"library.txt\" %}{% INCLUDE \"child.txt\" %}{% INCLUDE \"leaf.txt\" %}");

            var includedFiles = new Template(entry).IncludedFiles;

            Assert.HasCount(3, includedFiles);
            CollectionAssert.AreEquivalent(
                new[] { Path.GetFullPath(library), Path.GetFullPath(child), Path.GetFullPath(leaf) },
                includedFiles.ToArray());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Verifies stable position-bearing parse failures for malformed delimiters.
    /// </summary>
    [TestMethod]
    [DataRow("before {{ value", "'}}' expected", 15)]
    [DataRow("before {% IF x %}body", "ENDIF expected", 17)]
    [DataRow("before {# note", "'#}' expected", 14)]
    public void UnterminatedSyntaxRetainsItsFailureKindAndPosition(string source, string expectedMessage, int expectedPosition)
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(directory, "invalid.txt", source);

            var exception = Assert.ThrowsExactly<TemplateParseException>(() => new Template(path));

            StringAssert.Contains(exception.Message, expectedMessage, StringComparison.Ordinal);
            Assert.AreEqual(expectedPosition, exception.Position);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Creates a unique directory for characterization inputs.
    /// </summary>
    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"RTemplates.Characterization.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Writes one template source into a characterization directory.
    /// </summary>
    private static string Write(string directory, string name, string content)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
