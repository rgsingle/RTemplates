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
        var directory = CreateDirectory();
        try
        {
            var path = Write(
                directory,
                "procedure.txt",
                "{% DEFINE \"setup\" WITH equipment, mode = \"standard\" %}Setup {{ equipment }} ({{ mode }});{% ENDDEFINE %}" +
                "{% DEFINE \"verify\" WITH expected %}Verify {{ expected }};{% ENDDEFINE %}" +
                "{% DEFINE \"procedure\" WITH equipment, expected, mode = \"safe\" %}" +
                "{% CALL \"setup\" WITH equipment, mode %}{% CALL \"verify\" WITH expected %}" +
                "{% ENDDEFINE %}" +
                "{% CALL \"procedure\" WITH device AS equipment, target AS expected %}");
            var context = new Dictionary<string, object?>
            {
                ["device"] = "scope",
                ["target"] = "waveform"
            };

            var rendered = new Template(path).Render(context);

            Assert.AreEqual("Setup scope (safe);Verify waveform;", rendered);
            Assert.IsFalse(context.ContainsKey("equipment"));
            Assert.IsFalse(context.ContainsKey("mode"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures transitive definition imports resolve relative to each importing source.
    /// </summary>
    [TestMethod]
    public void ImportLoadsNestedDefinitionLibrariesRelativeToTheirSources()
    {
        var directory = CreateDirectory();
        try
        {
            var libraryDirectory = Path.Combine(directory, "library");
            Directory.CreateDirectory(libraryDirectory);
            Write(directory, "entry.txt", "{% IMPORT \"library/procedures.txt\" %}{% CALL \"announce\" WITH title %}");
            Write(libraryDirectory, "procedures.txt", "{% IMPORT \"shared.txt\" %}{% DEFINE \"announce\" WITH title %}{% CALL \"prefix\" WITH title %}!{% ENDDEFINE %}");
            Write(libraryDirectory, "shared.txt", "{% DEFINE \"prefix\" WITH title %}Procedure: {{ title }}{% ENDDEFINE %}");

            var rendered = new Template(Path.Combine(directory, "entry.txt")).Render(
                new Dictionary<string, object?> { ["title"] = "Calibration" });

            Assert.AreEqual("Procedure: Calibration!", rendered);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures a shared transitive library is imported once through a diamond-shaped graph.
    /// </summary>
    [TestMethod]
    public void SharedTransitiveImportIsDeduplicatedAcrossLibraries()
    {
        var directory = CreateDirectory();
        try
        {
            var shared = Write(directory, "shared.txt", "{% DEFINE \"shared\" %}shared{% ENDDEFINE %}");
            var left = Write(directory, "left.txt",
                "{% IMPORT \"shared.txt\" %}{% DEFINE \"left\" %}L:{% CALL \"shared\" %}{% ENDDEFINE %}");
            var right = Write(directory, "right.txt",
                "{% IMPORT \"./shared.txt\" %}{% DEFINE \"right\" %}R:{% CALL \"shared\" %}{% ENDDEFINE %}");
            var entry = Write(directory, "entry.txt",
                "{% IMPORT \"left.txt\" %}{% IMPORT \"right.txt\" %}{% CALL \"left\" %}|{% CALL \"right\" %}");

            var template = new Template(entry);

            Assert.AreEqual("L:shared|R:shared", template.Render(new Dictionary<string, object?>()));
            CollectionAssert.AreEquivalent(
                new[] { Path.GetFullPath(shared), Path.GetFullPath(left), Path.GetFullPath(right) },
                template.IncludedFiles.ToArray());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures calls execute correctly from conditional and loop-scoped bodies.
    /// </summary>
    [TestMethod]
    public void CallsWorkInsideConditionsAndLoops()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(
                directory,
                "loop.txt",
                "{% DEFINE \"step\" WITH item, sequence %}{{ sequence + 1 }}={{ item }};{% ENDDEFINE %}" +
                "{% IF enabled %}{% FOREACH value IN values INDEX sequence %}" +
                "{% CALL \"step\" WITH value AS item, sequence %}{% ENDFOREACH %}{% ENDIF %}");
            var context = new Dictionary<string, object?>
            {
                ["enabled"] = true,
                ["values"] = new[] { "A", "B" }
            };

            Assert.AreEqual("1=A;2=B;", new Template(path).Render(context));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures an isolated definition cannot access caller variables that were not mapped.
    /// </summary>
    [TestMethod]
    public void CallContextDoesNotInheritUnmappedCallerVariables()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(
                directory,
                "isolation.txt",
                "{% DEFINE \"leak\" %}{{ privateValue }}{% ENDDEFINE %}{% CALL \"leak\" %}");
            var template = new Template(path);

            var exception = Assert.ThrowsExactly<TemplateRenderException>(() =>
                template.Render(new Dictionary<string, object?> { ["privateValue"] = "secret" }));
            Assert.IsInstanceOfType<RTemplates.Dynamic.ExpressionParseException>(exception.InnerException);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures optional defaults can reference parameters already evaluated in declaration order.
    /// </summary>
    [TestMethod]
    public void DefinitionDefaultsCanReferenceEarlierParameters()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(
                directory,
                "defaults.txt",
                "{% DEFINE \"label\" WITH name, suffix = name + \"!\" %}{{ name }}{{ suffix }}{% ENDDEFINE %}" +
                "{% CALL \"label\" WITH name %}");

            Assert.AreEqual("AdaAda!", new Template(path).Render(
                new Dictionary<string, object?> { ["name"] = "Ada" }));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures malformed, duplicated, missing, or unknown call interfaces fail with actionable parse errors.
    /// </summary>
    [TestMethod]
    [DataRow("{% CALL \"missing\" %}", "was not found")]
    [DataRow("{% DEFINE \"duplicate\" %}A{% ENDDEFINE %}{% DEFINE \"duplicate\" %}B{% ENDDEFINE %}", "more than once")]
    [DataRow("{% DEFINE \"required\" WITH value %}{% ENDDEFINE %}{% CALL \"required\" %}", "missing required parameter")]
    [DataRow("{% DEFINE \"known\" WITH value %}{% ENDDEFINE %}{% CALL \"known\" WITH source AS unknown %}", "does not define parameter")]
    [DataRow("{% DEFINE \"known\" WITH value %}{% ENDDEFINE %}{% CALL \"known\" WITH first AS value, second AS value %}", "more than once")]
    [DataRow("{% DEFINE \"known\" WITH required, optional = 1, later %}{% ENDDEFINE %}", "cannot follow")]
    public void InvalidDefinitionsAreRejected(string source, string error)
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(directory, "invalid.txt", source);

            var exception = Assert.ThrowsExactly<TemplateParseException>(() => new Template(path));

            StringAssert.Contains(exception.Message, error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures mutually recursive definitions are rejected before rendering.
    /// </summary>
    [TestMethod]
    public void RecursiveDefinitionCycleIsRejectedDuringParsing()
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(
                directory,
                "cycle.txt",
                "{% DEFINE \"a\" %}{% CALL \"b\" %}{% ENDDEFINE %}" +
                "{% DEFINE \"b\" %}{% CALL \"a\" %}{% ENDDEFINE %}{% CALL \"a\" %}");

            var exception = Assert.ThrowsExactly<InvalidOperationException>(() => new Template(path));

            StringAssert.Contains(exception.Message, "Recursive definition");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures circular definition-library imports fail instead of recursively parsing.
    /// </summary>
    [TestMethod]
    public void CircularDefinitionImportsAreRejected()
    {
        var directory = CreateDirectory();
        try
        {
            Write(directory, "a.txt", "{% IMPORT \"b.txt\" %}{% DEFINE \"a\" %}A{% ENDDEFINE %}");
            var second = Write(directory, "b.txt", "{% IMPORT \"a.txt\" %}{% DEFINE \"b\" %}B{% ENDDEFINE %}");

            var exception = Assert.ThrowsExactly<TemplateParseException>(() =>
                new Template(second, new[] { Path.Combine(directory, "a.txt") }));

            StringAssert.Contains(exception.Message, "Circular definition import");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures imported definition libraries cannot leak ordinary rendered content into entry documents.
    /// </summary>
    [TestMethod]
    public void ImportedDefinitionLibraryRejectsRenderableContent()
    {
        var directory = CreateDirectory();
        try
        {
            var library = Write(directory, "library.txt", "not allowed{% DEFINE \"safe\" %}Safe{% ENDDEFINE %}");
            var entry = Write(directory, "entry.txt", "{% IMPORT \"library.txt\" %}{% CALL \"safe\" %}");

            var exception = Assert.ThrowsExactly<TemplateParseException>(() => new Template(entry));

            StringAssert.Contains(exception.Message, "only definitions");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Creates a unique filesystem directory for template-language tests.
    /// </summary>
    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"RTemplates.Definitions.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Writes a test template relative to the supplied temporary directory.
    /// </summary>
    private static string Write(string directory, string name, string content)
    {
        var path = Path.Combine(directory, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }
}
