using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicIfStatementTests
{
    [TestMethod]
    [DataRow(true, "Included")]
    [DataRow(false, "")]
    public void IfStatementConditionallyIncludesTemplate(bool condition, string expected)
    {
        var template = CoreTemplateFixture.Load("If", "Conditional.txt");
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = condition
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Before" + expected + "After", rendered);
    }

    [TestMethod]
    [DataRow(20, "Adult")]
    [DataRow(16, "")]
    public void IfStatementUsesExpressionParserForCondition(int age, string expected)
    {
        var template = CoreTemplateFixture.Load("If", "ConditionParser.txt");
        var context = new Dictionary<string, object?>
        {
            ["age"] = age
        };

        var rendered = template.Render(context);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void IfStatementSupportsElse()
    {
        var template = CoreTemplateFixture.Load("If", "Else.txt");
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = false
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Disabled", rendered);
    }

    [TestMethod]
    public void IfStatementSupportsNestedIf()
    {
        var template = CoreTemplateFixture.Load("If", "Nested.txt");
        var context = new Dictionary<string, object?>
        {
            ["outer"] = true,
            ["inner"] = true
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Both", rendered);
    }

    [TestMethod]
    [DataRow(90, "A")]
    [DataRow(89, "B")]
    [DataRow(85, "B")]
    [DataRow(80, "B")]
    [DataRow(79, "C")]
    [DataRow(70, "C")]
    [DataRow(69, "F")]
    public void IfStatementSelectsCorrectElseIfBranch(int score, string expected)
    {
        var template = CoreTemplateFixture.Load("If", "ElseIf.txt");
        var context = new Dictionary<string, object?>
        {
            ["score"] = score
        };

        var rendered = template.Render(context);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void IfStatementElseIfFallsThroughToElse()
    {
        var template = CoreTemplateFixture.Load("If", "ElseIfFallsThrough.txt");
        var context = new Dictionary<string, object?>
        {
            ["score"] = 60
        };

        var rendered = template.Render(context);

        Assert.AreEqual("F", rendered);
    }

    [TestMethod]
    [DataRow("If", "MismatchedNestedEnd.txt")]
    [DataRow("For", "MismatchedNestedEnd.txt")]
    [DataRow("ForEach", "MismatchedNestedEnd.txt")]
    public void BlockStatementsRejectMismatchedNestedBlockEnds(string category, string templateFile)
    {
        Assert.ThrowsExactly<TemplateParseException>(() =>
            CoreTemplateFixture.Load(category, templateFile));
    }

    [TestMethod]
    [DataRow("LowerIf.txt")]
    [DataRow("LowerElse.txt")]
    [DataRow("LowerElseIf.txt")]
    [DataRow("LowerEndIf.txt")]
    public void StatementKeywordsAreCaseSensitive(string templateFile)
    {
        Assert.ThrowsExactly<TemplateParseException>(() =>
            CoreTemplateFixture.Load("If", templateFile));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void IfStatementWorksAcrossMultipleLines(bool enabled)
    {
        var template = CoreTemplateFixture.Load("If", "MultilineConditional.txt");
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = enabled
        };

        var rendered = template.Render(context);
        var newline = Environment.NewLine;
        var expected = enabled
            ? $"Header{newline}{newline}  Included{newline}{newline}Footer"
            : $"Header{newline}{newline}Footer";

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void ElseIfStatementWorksAcrossMultipleLines()
    {
        var template = CoreTemplateFixture.Load("If", "MultilineElseIf.txt");
        var context = new Dictionary<string, object?>
        {
            ["score"] = 85
        };

        var rendered = template.Render(context);

        Assert.AreEqual($"{Environment.NewLine}B{Environment.NewLine}", rendered);
    }

    [TestMethod]
    public void IfStatementCanIncludeExpressions()
    {
        var template = CoreTemplateFixture.Load("If", "Expression.txt");
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = true,
            ["subtotal"] = 25,
            ["tax"] = 5
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Total: 30", rendered);
    }
}
