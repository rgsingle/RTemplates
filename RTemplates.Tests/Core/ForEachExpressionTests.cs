using RTemplates.Core;
using RTemplates.Dynamic;

namespace RTemplates.Tests.Core;

/// <summary>
/// Verifies expression-based FOREACH sources and their compatibility with existing loops.
/// </summary>
[TestClass]
public class ForEachExpressionTests
{
    /// <summary>
    /// Renders nested object and array lookups with independent loop indexes.
    /// </summary>
    [TestMethod]
    public void NestedExpressionsUseOuterScopeAndKeepCallerValues()
    {
        var groups = new object?[]
        {
            new Dictionary<string, object?> { ["steps"] = new[] { "A", "B" } },
            new Dictionary<string, object?> { ["steps"] = new[] { "C" } }
        };
        var root = new Dictionary<string, object?> { ["groups"] = groups };
        var values = new Dictionary<string, object?> { ["root"] = root, ["index"] = 42 };
        WithTemplate("nested.txt", path =>
            Assert.AreEqual("0:0=A;0:1=B;1:0=C;42", new Template(path).Render(values)));
        Assert.AreEqual(42, values["index"]);
        Assert.IsFalse(values.ContainsKey("group"));
    }

    /// <summary>
    /// Evaluates a collection once per loop entry and never in an unentered branch.
    /// </summary>
    [TestMethod]
    public void CollectionExpressionsEvaluateOnceInIncomingScope()
    {
        var probe = new CollectionProbe();
        var values = new Dictionary<string, object?>
        {
            ["probe"] = probe,
            ["groups"] = new[] { 1, 2 },
            ["item"] = 7
        };
        WithTemplate("evaluation.txt", path =>
            Assert.AreEqual("0=1;0=2;", new Template(path).Render(values)));
        Assert.AreEqual(2, probe.Calls);
        Assert.AreEqual(7, values["item"]);
        WithTemplate("inline-01.txt", path =>
            Assert.AreEqual("7", new Template(path).Render(values)));
        Assert.AreEqual(3, probe.Calls);
    }

    /// <summary>
    /// Resolves collection expressions through typed members and definition parameters.
    /// </summary>
    [TestMethod]
    public void CollectionExpressionsWorkInDefinitionScopeAndWithTypedProperties()
    {
        var procedure = new Dictionary<string, object?>
        {
            ["details"] = new Dictionary<string, object?> { ["steps"] = new[] { "build" } }
        };
        var values = new Dictionary<string, object?>
        {
            ["procedure"] = procedure,
            ["probe"] = new CollectionProbe()
        };
        WithTemplate("definition.txt", path => Assert.AreEqual("buildship", new Template(path).Render(values)));
    }

    /// <summary>
    /// Recognizes INDEX only as a top-level clause, including a collection named INDEX.
    /// </summary>
    [TestMethod]
    public void IndexKeywordDoesNotSplitNestedExpressionsOrIdentifiers()
    {
        var root = new Dictionary<string, object?>
        {
            ["INDEX"] = new Dictionary<string, object?> { ["a\" INDEX b"] = new[] { "x" } }
        };
        var values = new Dictionary<string, object?>
        {
            ["root"] = root,
            ["INDEX"] = new[] { "y" },
            ["INDEXED"] = new[] { "z" }
        };
        WithTemplate("index.txt", path => Assert.AreEqual("0xy0z", new Template(path).Render(values)));

        WithTemplate("inline-02.txt", path =>
            AssertRenderFailure<InvalidOperationException>(() =>
                new Template(path).Render(new Dictionary<string, object?> { ["INDEX"] = "b" })));
    }

    /// <summary>
    /// Rejects malformed statement clauses and delimiters at template load time.
    /// </summary>
    [TestMethod]
    [DataRow("invalid-01.txt")]
    [DataRow("invalid-02.txt")]
    [DataRow("invalid-03.txt")]
    [DataRow("invalid-04.txt")]
    [DataRow("invalid-05.txt")]
    [DataRow("invalid-06.txt")]
    [DataRow("invalid-07.txt")]
    [DataRow("invalid-08.txt")]
    public void InvalidHeadersFailAtTemplateLoad(string fileName)
    {
        WithTemplate(fileName, path => Assert.ThrowsExactly<TemplateParseException>(() => new Template(path)));
    }

    /// <summary>
    /// Keeps named-variable errors and exposes expression and indexing failures.
    /// </summary>
    [TestMethod]
    public void CollectionFailuresAreNotHidden()
    {
        var root = new Dictionary<string, object?>
        {
            ["null"] = null,
            ["scalar"] = 1,
            ["empty"] = Array.Empty<string>(),
            ["entries"] = new object?[] { new Dictionary<string, object?>() }
        };
        var values = new Dictionary<string, object?> { ["root"] = root };
        WithTemplate("inline-03.txt", path =>
            AssertRenderFailure<KeyNotFoundException>(() => new Template(path).Render(values)));
        WithTemplate("inline-04.txt", path =>
            AssertRenderFailure<ExpressionParseException>(() => new Template(path).Render(values)));
        WithTemplate("inline-05.txt", path =>
            AssertRenderFailure<InvalidOperationException>(() => new Template(path).Render(values)));
        WithTemplate("inline-06.txt", path =>
            AssertRenderFailure<InvalidOperationException>(() => new Template(path).Render(values)));
        WithTemplate("inline-07.txt", path =>
            AssertRenderFailure<KeyNotFoundException>(() => new Template(path).Render(values)));
        WithTemplate("inline-08.txt", path =>
            Assert.AreEqual("ab", new Template(path).Render(values)));
    }

    /// <summary>
    /// Accepts keyword-named variables and treats unbound literals as non-array expressions.
    /// </summary>
    [TestMethod]
    [DataRow("true")]
    [DataRow("false")]
    [DataRow("null")]
    public void LiteralSourcesPreserveVariablePrecedence(string name)
    {
        WithTemplate("literal-" + name + ".txt", path =>
        {
            var template = new Template(path);
            var error = AssertRenderFailure<InvalidOperationException>(() => template.Render(null));
            StringAssert.Contains(error.Message, "expression");
            Assert.AreEqual("value", template.Render(new Dictionary<string, object?> { [name] = new[] { "value" } }));
        });
    }

    /// <summary>
    /// Checks the original error inside the source-aware render exception.
    /// </summary>
    private static T AssertRenderFailure<T>(Action render) where T : Exception
    {
        var exception = Assert.ThrowsExactly<TemplateRenderException>(render);
        Assert.IsInstanceOfType<T>(exception.InnerException);
        return (T)exception.InnerException!;
    }

    /// <summary>Runs an assertion against a checked-in template.</summary>
    private static void WithTemplate(string name, Action<string> action) =>
        action(CoreTemplateFixture.GetTemplatePath("ForEachExpressions", name));

    /// <summary>
    /// Counts collection evaluations and returns values derived from the caller scope.
    /// </summary>
    public sealed class CollectionProbe
    {
        public int Calls { get; private set; }
        public string[] Steps => new[] { "ship" };

        /// <summary>
        /// Returns one step for the current outer value.
        /// </summary>
        public int[] GetSteps(int value)
        {
            Calls++;
            return new[] { value };
        }
    }
}
