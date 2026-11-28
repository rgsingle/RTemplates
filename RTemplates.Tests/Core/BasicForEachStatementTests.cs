using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicForEachStatementTests
{
    [TestMethod]
    public void ForEachStatementRendersEveryArrayElement()
    {
        var template = CoreTemplateFixture.Load("ForEach", "Names.txt");
        var context = new Dictionary<string, object?>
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
        var template = CoreTemplateFixture.Load("ForEach", "Numbers.txt");
        var context = new Dictionary<string, object?>
        {
            ["values"] = new[] { 2, 4, 6 }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[2][4][6]", rendered);
    }

    [TestMethod]
    public void ForEachStatementWithEmptyArrayRendersNothing()
    {
        var template = CoreTemplateFixture.Load("ForEach", "EmptyArray.txt");
        var context = new Dictionary<string, object?>
        {
            ["items"] = Array.Empty<string>()
        };

        var rendered = template.Render(context);

        Assert.AreEqual("BeforeAfter", rendered);
    }

    [TestMethod]
    public void ForEachStatementCanContainIfStatement()
    {
        var template = CoreTemplateFixture.Load("ForEach", "NestedIf.txt");
        var context = new Dictionary<string, object?>
        {
            ["values"] = new[] { 1, 3, 5 }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("35", rendered);
    }

    [TestMethod]
    public void ForEachStatementRendersMultilineBodyForEachIteration()
    {
        var template = CoreTemplateFixture.Load("ForEach", "MultilineIteration.txt");
        var context = new Dictionary<string, object?>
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
        var template = CoreTemplateFixture.Load("ForEach", "MultilineEmptyArray.txt");
        var context = new Dictionary<string, object?>
        {
            ["names"] = Array.Empty<string>()
        };

        var rendered = template.Render(context);

        Assert.AreEqual($"Start{Environment.NewLine}{Environment.NewLine}End", rendered);
    }

    [TestMethod]
    public void ForEachStatementExposesZeroBasedIndexForNumberedItems()
    {
        var template = CoreTemplateFixture.Load("ForEach", "NumberedItems.txt");
        var context = new Dictionary<string, object?>
        {
            ["items"] = new[] { "Prepare", "Build", "Release" },
            ["index"] = 42
        };

        var rendered = template.Render(context);
        var newline = Environment.NewLine;

        Assert.AreEqual($"Items:{newline}1. Prepare{newline}2. Build{newline}3. Release{newline}", rendered);
        Assert.AreEqual(42, context["index"]);
    }

    [TestMethod]
    public void ForEachStatementAllowsNamingTheIndexVariable()
    {
        var template = CoreTemplateFixture.Load("ForEach", "NamedIndex.txt");
        var context = new Dictionary<string, object?>
        {
            ["items"] = new[] { "Prepare", "Build", "Release" }
        };

        var rendered = template.Render(context);

        Assert.AreEqual($"Items:{Environment.NewLine}1. Prepare{Environment.NewLine}2. Build{Environment.NewLine}3. Release{Environment.NewLine}", rendered);
    }

    [TestMethod]
    public void NestedForEachStatementsRetainOuterIndexAndResetInnerIndex()
    {
        var template = CoreTemplateFixture.Load("ForEach", "NestedIterations.txt");
        var context = new Dictionary<string, object?>
        {
            ["groups"] = new[]
            {
                new[] { 1, 2 },
                new[] { 3, 4, 5 }
            }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[0:0=1;1=2;|1:0=3;1=4;2=5;|]", rendered);
    }
}
