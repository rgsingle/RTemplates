using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicForStatementTests
{
    [TestMethod]
    public void ForStatementIteratesToLiteralUpperBound()
    {
        var template = CoreTemplateFixture.Load("For", "LiteralUpperBound.txt");

        var rendered = template.Render(null);

        Assert.AreEqual("012", rendered);
    }

    [TestMethod]
    public void ForStatementUsesUpperBoundFromContext()
    {
        var template = CoreTemplateFixture.Load("For", "ContextUpperBound.txt");
        var context = new Dictionary<string, object?>
        {
            ["count"] = 4
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[0][1][2][3]", rendered);
        Assert.IsFalse(context.ContainsKey("index"));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-3)]
    public void ForStatementWithNonPositiveUpperBoundRendersNothing(int count)
    {
        var template = CoreTemplateFixture.Load("For", "ZeroUpperBound.txt");
        var context = new Dictionary<string, object?>
        {
            ["count"] = count
        };

        var rendered = template.Render(context);

        Assert.AreEqual("BeforeAfter", rendered);
    }

    [TestMethod]
    public void ForStatementRendersMultilineBodyForEachIteration()
    {
        var template = CoreTemplateFixture.Load("For", "MultilineIteration.txt");
        var context = new Dictionary<string, object?>
        {
            ["count"] = 2
        };

        var rendered = template.Render(context);
        var newline = Environment.NewLine;

        Assert.AreEqual($"Start{newline}{newline}  Item 0{newline}{newline}  Item 1{newline}{newline}End", rendered);
    }

    [TestMethod]
    public void ForStatementRendersMultilineBodyForZeroIterations()
    {
        var template = CoreTemplateFixture.Load("For", "MultilineZeroIterations.txt");
        var context = new Dictionary<string, object?>
        {
            ["count"] = 0
        };

        var rendered = template.Render(context);

        Assert.AreEqual($"Start{Environment.NewLine}{Environment.NewLine}End", rendered);
    }

    [TestMethod]
    public void ForStatementCanContainIfStatement()
    {
        var template = CoreTemplateFixture.Load("For", "NestedIf.txt");
        var context = new Dictionary<string, object?>
        {
            ["count"] = 4
        };

        var rendered = template.Render(context);

        Assert.AreEqual("23", rendered);
    }
}
