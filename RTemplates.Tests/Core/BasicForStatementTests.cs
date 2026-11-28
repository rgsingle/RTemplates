using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicForStatementTests
{
    [TestMethod]
    public void ForStatementIteratesToLiteralUpperBound()
    {
        var template = new Template("{% FOR i IN 3 %}{{i}}{% ENDFOR %}");

        var rendered = template.Render(null);

        Assert.AreEqual("012", rendered);
    }

    [TestMethod]
    public void ForStatementUsesUpperBoundFromContext()
    {
        var template = new Template("{% FOR index IN count %}[{{index}}]{% ENDFOR %}");
        var context = new Dictionary<string, object>
        {
            ["count"] = 4
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[0][1][2][3]", rendered);
        Assert.IsFalse(context.ContainsKey("index"));
    }

    [TestMethod]
    public void ForStatementWithZeroUpperBoundRendersNothing()
    {
        var template = new Template("Before{% FOR i IN count %}{{i}}{% ENDFOR %}After");
        var context = new Dictionary<string, object>
        {
            ["count"] = 0
        };

        var rendered = template.Render(context);

        Assert.AreEqual("BeforeAfter", rendered);
    }

    [TestMethod]
    public void ForStatementRendersMultilineBodyForEachIteration()
    {
        var template = new Template("Start\n{% FOR i IN count %}\n  Item {{i}}\n{% ENDFOR %}\nEnd");
        var context = new Dictionary<string, object>
        {
            ["count"] = 2
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Start\n\n  Item 0\n\n  Item 1\n\nEnd", rendered);
    }

    [TestMethod]
    public void ForStatementRendersMultilineBodyForZeroIterations()
    {
        var template = new Template("Start\n{% FOR i IN count %}\n  Item {{i}}\n{% ENDFOR %}\nEnd");
        var context = new Dictionary<string, object>
        {
            ["count"] = 0
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Start\n\nEnd", rendered);
    }

    [TestMethod]
    public void ForStatementCanContainIfStatement()
    {
        var template = new Template("{% FOR i IN count %}{% IF i > 1 %}{{i}}{% ENDIF %}{% ENDFOR %}");
        var context = new Dictionary<string, object>
        {
            ["count"] = 4
        };

        var rendered = template.Render(context);

        Assert.AreEqual("23", rendered);
    }
}
