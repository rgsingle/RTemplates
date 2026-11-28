using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicCommentTests
{
    [TestMethod]
    public void SimpleParsing()
    {
        var template = CoreTemplateFixture.Load("Comments", "SimpleParsing.txt");

        var rendered = template.Render(null);
        var indentation = new string('\t', 3);

        Assert.AreEqual(
            $"Hello World!{Environment.NewLine}{indentation}{Environment.NewLine}{indentation}This is a template.{Environment.NewLine}{indentation}This is more of a template.",
            rendered);
    }

    [TestMethod]
    public void SingleLineCommentIsRemoved()
    {
        var template = CoreTemplateFixture.Load("Comments", "SingleLine.txt");

        var rendered = template.Render(null);

        Assert.AreEqual("Before  After", rendered);
    }

    [TestMethod]
    public void InlineCommentIsRemovedWithoutLeavingTextInPlace()
    {
        var template = CoreTemplateFixture.Load("Comments", "Inline.txt");

        var rendered = template.Render(null);

        Assert.AreEqual("HelloWorld", rendered);
    }

    [TestMethod]
    public void EmptyCommentIsRemoved()
    {
        var template = CoreTemplateFixture.Load("Comments", "Empty.txt");

        var rendered = template.Render(null);

        Assert.AreEqual("BeforeAfter", rendered);
    }

    [TestMethod]
    public void MultilineCommentIsRemoved()
    {
        var template = CoreTemplateFixture.Load("Comments", "Multiline.txt");

        var rendered = template.Render(null);

        Assert.AreEqual($"Before{Environment.NewLine}{Environment.NewLine}After", rendered);
    }

    [TestMethod]
    public void MultipleCommentBlocksAreRemoved()
    {
        var template = CoreTemplateFixture.Load("Comments", "Multiple.txt");

        var rendered = template.Render(null);

        Assert.AreEqual("ABC", rendered);
    }
}
