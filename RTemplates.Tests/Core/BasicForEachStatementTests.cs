using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicForEachStatementTests
{
    [TestMethod]
    public void ForEachStatementRendersEveryArrayElement()
    {
        var template = new Template("{% FOREACH name IN names %}{{name}} {% ENDFOREACH %}");
        var context = new Dictionary<string, object>
        {
            ["names"] = new[] { "Ada", "Grace", "Linus" }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Ada Grace Linus ", rendered);
        Assert.IsFalse(context.ContainsKey("name"));
    }

    [TestMethod]
    public void ForEachStatementSupportsNumericArrayElements()
    {
        var template = new Template("{% FOREACH value IN values %}[{{value}}]{% ENDFOREACH %}");
        var context = new Dictionary<string, object>
        {
            ["values"] = new[] { 2, 4, 6 }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[2][4][6]", rendered);
    }

    [TestMethod]
    public void ForEachStatementWithEmptyArrayRendersNothing()
    {
        var template = new Template("Before{% FOREACH item IN items %}{{item}}{% ENDFOREACH %}After");
        var context = new Dictionary<string, object>
        {
            ["items"] = Array.Empty<string>()
        };

        var rendered = template.Render(context);

        Assert.AreEqual("BeforeAfter", rendered);
    }

    [TestMethod]
    public void ForEachStatementCanContainIfStatement()
    {
        var template = new Template("{% FOREACH value IN values %}{% IF value > 2 %}{{value}}{% ENDIF %}{% ENDFOREACH %}");
        var context = new Dictionary<string, object>
        {
            ["values"] = new[] { 1, 3, 5 }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("35", rendered);
    }

    [TestMethod]
    public void ForEachStatementRendersMultilineBodyForEachIteration()
    {
        var template = new Template("Start\n{% FOREACH name IN names %}\n  Hello {{name}}\n{% ENDFOREACH %}\nEnd");
        var context = new Dictionary<string, object>
        {
            ["names"] = new[] { "Ada", "Grace" }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Start\n\n  Hello Ada\n\n  Hello Grace\n\nEnd", rendered);
    }

    [TestMethod]
    public void ForEachStatementRendersMultilineBodyForEmptyArray()
    {
        var template = new Template("Start\n{% FOREACH name IN names %}\n  Hello {{name}}\n{% ENDFOREACH %}\nEnd");
        var context = new Dictionary<string, object>
        {
            ["names"] = Array.Empty<string>()
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Start\n\nEnd", rendered);
    }
}
