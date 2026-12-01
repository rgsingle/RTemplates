using RTemplates.Core;

namespace RTemplates.Tests.Core;

/// <summary>
/// Verifies reusable definition parsing, composition, context isolation, and validation behavior.
/// </summary>
[TestClass]
public class BasicDefinitionStatementTests
{
    /// <summary>
    /// Ensures procedure calls compose subprocedures, apply defaults, and leave caller variables unchanged.
    /// </summary>
    [TestMethod]
    public void DefinitionsRenderParameterizedSubproceduresWithDefaults()
    {
        var context = new Dictionary<string, object?>
        {
            ["device"] = "scope",
            ["target"] = "waveform"
        };
        var rendered = new Template(Fixture("procedure.txt")).Render(context);

        Assert.AreEqual("Setup scope (safe);Verify waveform;", rendered);
        Assert.IsFalse(context.ContainsKey("equipment"));
        Assert.IsFalse(context.ContainsKey("mode"));
    }

    /// <summary>
    /// Ensures transitive definition imports resolve relative to each importing source.
    /// </summary>
    [TestMethod]
    public void ImportLoadsNestedDefinitionLibrariesRelativeToTheirSources()
    {
        var rendered = new Template(Fixture("Nested", "entry.txt")).Render(
            new Dictionary<string, object?> { ["title"] = "Calibration" });

        Assert.AreEqual("Procedure: Calibration!", rendered);
    }

    /// <summary>
    /// Ensures a shared transitive library is imported once through a diamond-shaped graph.
    /// </summary>
    [TestMethod]
    public void SharedTransitiveImportIsDeduplicatedAcrossLibraries()
    {
        var shared = Fixture("Diamond", "shared.txt");
        var left = Fixture("Diamond", "left.txt");
        var right = Fixture("Diamond", "right.txt");
        var template = new Template(Fixture("Diamond", "entry.txt"));

        Assert.AreEqual("L:shared|R:shared", template.Render(new Dictionary<string, object?>()));
        CollectionAssert.AreEquivalent(
            new[] { Path.GetFullPath(shared), Path.GetFullPath(left), Path.GetFullPath(right) },
            template.IncludedFiles.ToArray());
    }

    /// <summary>
    /// Ensures calls execute correctly from conditional and loop-scoped bodies.
    /// </summary>
    [TestMethod]
    public void CallsWorkInsideConditionsAndLoops()
    {
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = true,
            ["values"] = new[] { "A", "B" }
        };
        Assert.AreEqual("1=A;2=B;", new Template(Fixture("loop.txt")).Render(context));
    }

    /// <summary>
    /// Ensures an isolated definition cannot access caller variables that were not mapped.
    /// </summary>
    [TestMethod]
    public void CallContextDoesNotInheritUnmappedCallerVariables()
    {
        var template = new Template(Fixture("isolation.txt"));
        var exception = Assert.ThrowsExactly<TemplateRenderException>(() =>
            template.Render(new Dictionary<string, object?> { ["privateValue"] = "secret" }));
        Assert.IsInstanceOfType<RTemplates.Dynamic.ExpressionParseException>(exception.InnerException);
    }

    /// <summary>
    /// Ensures optional defaults can reference parameters already evaluated in declaration order.
    /// </summary>
    [TestMethod]
    public void DefinitionDefaultsCanReferenceEarlierParameters()
    {
        Assert.AreEqual("AdaAda!", new Template(Fixture("defaults.txt")).Render(
            new Dictionary<string, object?> { ["name"] = "Ada" }));
    }

    /// <summary>
    /// Ensures malformed, duplicated, missing, or unknown call interfaces fail with actionable parse errors.
    /// </summary>
    [TestMethod]
    [DataRow("missing.txt", "was not found")]
    [DataRow("duplicate.txt", "more than once")]
    [DataRow("required.txt", "missing required parameter")]
    [DataRow("unknown.txt", "does not define parameter")]
    [DataRow("duplicate-argument.txt", "more than once")]
    [DataRow("ordering.txt", "cannot follow")]
    public void InvalidDefinitionsAreRejected(string fileName, string error)
    {
        var exception = Assert.ThrowsExactly<TemplateParseException>(() => new Template(Fixture("Invalid", fileName)));
        StringAssert.Contains(exception.Message, error);
    }

    /// <summary>
    /// Ensures mutually recursive definitions are rejected before rendering.
    /// </summary>
    [TestMethod]
    public void RecursiveDefinitionCycleIsRejectedDuringParsing()
    {
        var exception = Assert.ThrowsExactly<InvalidOperationException>(() => new Template(Fixture("cycle.txt")));
        StringAssert.Contains(exception.Message, "Recursive definition");
    }

    /// <summary>
    /// Ensures circular definition-library imports fail instead of recursively parsing.
    /// </summary>
    [TestMethod]
    public void CircularDefinitionImportsAreRejected()
    {
        var exception = Assert.ThrowsExactly<TemplateParseException>(() =>
            new Template(Fixture("Circular", "b.txt"), new[] { Fixture("Circular", "a.txt") }));
        StringAssert.Contains(exception.Message, "Circular definition import");
    }

    /// <summary>
    /// Ensures imported definition libraries cannot leak ordinary rendered content into entry documents.
    /// </summary>
    [TestMethod]
    public void ImportedDefinitionLibraryRejectsRenderableContent()
    {
        var exception = Assert.ThrowsExactly<TemplateParseException>(() => new Template(Fixture("Renderable", "entry.txt")));
        StringAssert.Contains(exception.Message, "only definitions");
    }

    /// <summary>Resolves a checked-in definition fixture.</summary>
    private static string Fixture(params string[] parts) =>
        CoreTemplateFixture.GetTemplatePath("Definitions", Path.Combine(parts));
}
