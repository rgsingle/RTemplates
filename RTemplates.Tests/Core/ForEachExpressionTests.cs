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
        const string source = "{% FOREACH group IN root[\"groups\"] INDEX outer %}" +
            "{% FOREACH step IN root[\"groups\"][outer][\"steps\"] %}" +
            "{{ outer }}:{{ index }}={{ step }};{% ENDFOREACH %}{% ENDFOREACH %}{{ index }}";

        WithTemplate(source, path =>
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
        const string source = "{% FOREACH group IN groups %}" +
            "{% FOREACH item IN probe.GetSteps(group) INDEX n %}{{ n }}={{ item }};{% ENDFOREACH %}" +
            "{% ENDFOREACH %}{% IF false %}{% FOREACH item IN probe.GetSteps(item) %}x{% ENDFOREACH %}{% ENDIF %}";

        WithTemplate(source, path =>
            Assert.AreEqual("0=1;0=2;", new Template(path).Render(values)));
        Assert.AreEqual(2, probe.Calls);
        Assert.AreEqual(7, values["item"]);
        WithTemplate("{% FOREACH item IN probe.GetSteps(item) %}{{ item }}{% ENDFOREACH %}", path =>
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
        const string source = "{% DEFINE \"run\" WITH data %}" +
            "{% FOREACH step IN data[\"details\"][\"steps\"] %}{{ step }}{% ENDFOREACH %}" +
            "{% ENDDEFINE %}{% CALL \"run\" WITH procedure AS data %}" +
            "{% FOREACH step IN probe.Steps %}{{ step }}{% ENDFOREACH %}";

        WithTemplate(source, path => Assert.AreEqual("buildship", new Template(path).Render(values)));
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
        const string source = "{% FOREACH v IN (root[\"INDEX\"][\"a\\\" INDEX b\"]) INDEX n %}{{ n }}{{ v }}{% ENDFOREACH %}" +
            "{% FOREACH v IN INDEX %}{{ v }}{% ENDFOREACH %}" +
            "{% FOREACH v IN INDEXED INDEX INDEX %}{{ INDEX }}{{ v }}{% ENDFOREACH %}";

        WithTemplate(source, path => Assert.AreEqual("0xy0z", new Template(path).Render(values)));

        WithTemplate("{% FOREACH v IN \"a\" + INDEX %}x{% ENDFOREACH %}", path =>
            AssertRenderFailure<InvalidOperationException>(() =>
                new Template(path).Render(new Dictionary<string, object?> { ["INDEX"] = "b" })));
    }

    /// <summary>
    /// Rejects malformed statement clauses and delimiters at template load time.
    /// </summary>
    [TestMethod]
    [DataRow("{% FOREACH x IN items INDEX %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH x IN items INDEX 12 %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH x IN items INDEX y INDEX z %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH x IN items INDEX x %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH index IN items %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH x IN items[\"a\" %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH x IN items[(0] %}{% ENDFOREACH %}")]
    [DataRow("{% FOREACH x IN items[\"a] %}{% ENDFOREACH %}")]
    public void InvalidHeadersFailAtTemplateLoad(string source)
    {
        WithTemplate(source, path => Assert.ThrowsExactly<TemplateParseException>(() => new Template(path)));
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
        WithTemplate("{% FOREACH v IN missing %}x{% ENDFOREACH %}", path =>
            AssertRenderFailure<KeyNotFoundException>(() => new Template(path).Render(values)));
        WithTemplate("{% FOREACH v IN missing[0] %}x{% ENDFOREACH %}", path =>
            AssertRenderFailure<ExpressionParseException>(() => new Template(path).Render(values)));
        WithTemplate("{% FOREACH v IN root[\"null\"] %}x{% ENDFOREACH %}", path =>
            AssertRenderFailure<InvalidOperationException>(() => new Template(path).Render(values)));
        WithTemplate("{% FOREACH v IN root[\"scalar\"] %}x{% ENDFOREACH %}", path =>
            AssertRenderFailure<InvalidOperationException>(() => new Template(path).Render(values)));
        WithTemplate("{% FOREACH v IN root[\"entries\"][0][\"missing\"] %}x{% ENDFOREACH %}", path =>
            AssertRenderFailure<KeyNotFoundException>(() => new Template(path).Render(values)));
        WithTemplate("a{% FOREACH v IN root[\"empty\"] %}x{% ENDFOREACH %}b", path =>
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
        WithTemplate($"{{% FOREACH item IN {name} %}}{{{{ item }}}}{{% ENDFOREACH %}}", path =>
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

    /// <summary>
    /// Creates a temporary template for a single test and removes it afterward.
    /// </summary>
    private static void WithTemplate(string source, Action<string> action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"rtemplates-foreach-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(path, source);
            action(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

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
