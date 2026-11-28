using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicForEachStatementTests
{
    [TestMethod]
    public void ForEachStatementRendersEveryArrayElement()
    {
        var template = new Template(Path.Combine(AppContext.BaseDirectory, "Templates", "Core", "ForEach", "Names.txt"));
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
        var template = new Template(Path.Combine(AppContext.BaseDirectory, "Templates", "Core", "ForEach", "Numbers.txt"));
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
        var template = new Template(Path.Combine(AppContext.BaseDirectory, "Templates", "Core", "ForEach", "EmptyArray.txt"));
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
        var template = new Template(Path.Combine(AppContext.BaseDirectory, "Templates", "Core", "ForEach", "NestedIf.txt"));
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
        var template = new Template(Path.Combine(AppContext.BaseDirectory, "Templates", "Core", "ForEach", "MultilineIteration.txt"));
        var context = new Dictionary<string, object>
        {
            ["names"] = new[] { "Ada", "Grace" }
        };

        var rendered = template.Render(context);
        var newline = Environment.NewLine;

        Assert.AreEqual($"Start{newline}{newline}  Hello Ada{newline}{newline}  Hello Grace{newline}{newline}End", rendered);
    }

    [TestMethod]
    public void ForEachStatementRendersMultilineBodyForEmptyArray()
    {
        var template = new Template(Path.Combine(AppContext.BaseDirectory, "Templates", "Core", "ForEach", "MultilineEmptyArray.txt"));
        var context = new Dictionary<string, object>
        {
            ["names"] = Array.Empty<string>()
        };

        var rendered = template.Render(context);

        Assert.AreEqual($"Start{Environment.NewLine}{Environment.NewLine}End", rendered);
    }
}
