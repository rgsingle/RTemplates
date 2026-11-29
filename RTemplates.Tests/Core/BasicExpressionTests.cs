using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicExpressionTests
{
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
}
