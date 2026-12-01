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
        var entry = CoreTemplateFixture.GetTemplatePath(Path.Combine("Characterization", "Mixed"), "entry.txt");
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

    /// <summary>
    /// Verifies that public dependency reporting covers nested includes and imported libraries.
    /// </summary>
    [TestMethod]
    public void IncludedFilesContainsTheCompleteDeduplicatedSourceGraph()
    {
        var category = Path.Combine("Characterization", "Graph");
        var library = CoreTemplateFixture.GetTemplatePath(category, "library.txt");
        var child = CoreTemplateFixture.GetTemplatePath(category, "child.txt");
        var leaf = CoreTemplateFixture.GetTemplatePath(category, "leaf.txt");
        var entry = CoreTemplateFixture.GetTemplatePath(category, "entry.txt");

        var includedFiles = new Template(entry).IncludedFiles;

        Assert.HasCount(3, includedFiles);
        CollectionAssert.AreEquivalent(
            new[] { Path.GetFullPath(library), Path.GetFullPath(child), Path.GetFullPath(leaf) },
            includedFiles.ToArray());
    }

    /// <summary>
    /// Verifies stable position-bearing parse failures for malformed delimiters.
    /// </summary>
    [TestMethod]
    [DataRow("expression.txt", "'}}' expected", 15)]
    [DataRow("if.txt", "ENDIF expected", 17)]
    [DataRow("comment.txt", "'#}' expected", 14)]
    public void UnterminatedSyntaxRetainsItsFailureKindAndPosition(string fileName, string expectedMessage, int expectedPosition)
    {
        var path = CoreTemplateFixture.GetTemplatePath(Path.Combine("Characterization", "Invalid"), fileName);

        var exception = Assert.ThrowsExactly<TemplateParseException>(() => new Template(path));

        StringAssert.Contains(exception.Message, expectedMessage, StringComparison.Ordinal);
        Assert.AreEqual(expectedPosition, exception.Position);
    }
}
