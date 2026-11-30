using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicExpressionTests
{
    /// <summary>
    /// In-memory rendering evaluates context methods and can cause their side effects.
    /// </summary>
    [TestMethod]
    public void RenderExecutesContextMethods()
    {
        var path = Path.Combine(Path.GetTempPath(), $"RTemplates.Expression.{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(path, "{{ counter.Increment() }}");
            var counter = new Counter();
            var rendered = new Template(path).Render(new Dictionary<string, object?> { ["counter"] = counter });
            Assert.AreEqual("1", rendered);
            Assert.AreEqual(1, counter.Value);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// Provides a visible side effect for expression evaluation.
    /// </summary>
    public sealed class Counter
    {
        public int Value { get; private set; }

        /// <summary>
        /// Increments and returns the counter.
        /// </summary>
        public int Increment() => ++Value;
    }

    [TestMethod]
    [DataRow("Add.txt", "12")]
    [DataRow("Subtract.txt", "7")]
    [DataRow("Multiply.txt", "42")]
    [DataRow("Divide.txt", "4")]
    [DataRow("Modulo.txt", "2")]
    public void BasicArithmeticExpressionIsRendered(string templateFile, string expected)
    {
        var template = CoreTemplateFixture.Load("Expressions", templateFile);

        var rendered = template.Render(null);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    [DataRow("NameVariable.txt", "name", "Ada")]
    [DataRow("GreetingVariable.txt", "greeting", "Welcome")]
    public void StringVariableIsRendered(string templateFile, string variableName, string variableValue)
    {
        var template = CoreTemplateFixture.Load("Expressions", templateFile);
        var context = new Dictionary<string, object?>
        {
            [variableName] = variableValue
        };

        var rendered = template.Render(context);

        Assert.AreEqual(variableValue, rendered);
    }

    [TestMethod]
    public void IntegerVariableIsRendered()
    {
        var template = CoreTemplateFixture.Load("Expressions", "IntegerVariable.txt");
        var context = new Dictionary<string, object?>
        {
            ["count"] = 42
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Count: 42", rendered);
    }

    [TestMethod]
    public void NullContextValueIsRepresentableAndRejectedWhenRendered()
    {
        var template = CoreTemplateFixture.Load("Expressions", "NameVariable.txt");
        var context = new Dictionary<string, object?>
        {
            ["name"] = null
        };

        var exception = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(context));
        Assert.IsInstanceOfType<InvalidOperationException>(exception.InnerException);
    }

    [TestMethod]
    [DataRow("ContextAdd.txt", "30")]
    [DataRow("ContextSubtract.txt", "10")]
    [DataRow("ContextMultiply.txt", "200")]
    [DataRow("ContextDivide.txt", "2")]
    public void ArithmeticUsesVariablesFromRenderContext(string templateFile, string expected)
    {
        var template = CoreTemplateFixture.Load("Expressions", templateFile);
        var context = new Dictionary<string, object?>
        {
            ["left"] = 20,
            ["right"] = 10
        };

        var rendered = template.Render(context);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void ExpressionCanBeCombinedWithLiteralTextAndVariables()
    {
        var template = CoreTemplateFixture.Load("Expressions", "Combined.txt");
        var context = new Dictionary<string, object?>
        {
            ["name"] = "Ada",
            ["subtotal"] = 25,
            ["tax"] = 5
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Hello Ada, the total is 30.", rendered);
    }

    /// <summary>
    /// Keeps independently rendered contexts isolated when sharing one compiled template.
    /// </summary>
    [TestMethod]
    public async Task ConcurrentRendersKeepTheirContextValuesIsolated()
    {
        var template = CoreTemplateFixture.Load("Expressions", "ConcurrentRender.txt");
        var names = Enumerable.Range(0, 32).Select(index => $"name-{index}").ToArray();

        var results = await Task.WhenAll(names.Select(name => Task.Run(() =>
            template.Render(new Dictionary<string, object?> { ["name"] = name }))));

        CollectionAssert.AreEqual(
            names.Select(name => name + Environment.NewLine).ToArray(),
            results);
    }
}
