using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicExpressionTests
{
    [TestMethod]
    [DataRow("{{5 + 7}}", "12")]
    [DataRow("{{12 - 5}}", "7")]
    [DataRow("{{6 * 7}}", "42")]
    [DataRow("{{20 / 5}}", "4")]
    [DataRow("{{20 % 6}}", "2")]
    public void BasicArithmeticExpressionIsRendered(string templateText, string expected)
    {
        var template = new Template(templateText);

        var rendered = template.Render(null);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    [DataRow("name", "Ada")]
    [DataRow("greeting", "Welcome")]
    public void StringVariableIsRendered(string variableName, string variableValue)
    {
        var template = new Template("{{" + variableName + "}}");
        var context = new Dictionary<string, object>
        {
            [variableName] = variableValue
        };

        var rendered = template.Render(context);

        Assert.AreEqual(variableValue, rendered);
    }

    [TestMethod]
    public void IntegerVariableIsRendered()
    {
        var template = new Template("Count: {{count}}");
        var context = new Dictionary<string, object>
        {
            ["count"] = 42
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Count: 42", rendered);
    }

    [TestMethod]
    [DataRow("{{left + right}}", "30")]
    [DataRow("{{left - right}}", "10")]
    [DataRow("{{left * right}}", "200")]
    [DataRow("{{left / right}}", "2")]
    public void ArithmeticUsesVariablesFromRenderContext(string expression, string expected)
    {
        var template = new Template(expression);
        var context = new Dictionary<string, object>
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
        var template = new Template("Hello {{name}}, the total is {{subtotal + tax}}.");
        var context = new Dictionary<string, object>
        {
            ["name"] = "Ada",
            ["subtotal"] = 25,
            ["tax"] = 5
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Hello Ada, the total is 30.", rendered);
    }
}
