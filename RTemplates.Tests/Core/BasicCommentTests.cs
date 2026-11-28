using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicCommentTests
{
    [TestMethod]
    public void SimpleParsing()
    {
        var template = new Template(@"Hello World!
            {# This is a comment 
                A long multiline comment
            #}
            This is a template.
            This is more of a template.");

        var rendered = template.Render(null);

        Assert.AreEqual("Hello World!\n            \n            This is a template.\n            This is more of a template.", rendered);
    }

    [TestMethod]
    public void SingleLineCommentIsRemoved()
    {
        var template = new Template("Before {# one-line comment #} After");

        var rendered = template.Render(null);

        Assert.AreEqual("Before  After", rendered);
    }

    [TestMethod]
    public void InlineCommentIsRemovedWithoutLeavingTextInPlace()
    {
        var template = new Template("Hello{# comment #}World");

        var rendered = template.Render(null);

        Assert.AreEqual("HelloWorld", rendered);
    }

    [TestMethod]
    public void EmptyCommentIsRemoved()
    {
        var template = new Template("Before{##}After");

        var rendered = template.Render(null);

        Assert.AreEqual("BeforeAfter", rendered);
    }

    [TestMethod]
    public void MultilineCommentIsRemoved()
    {
        var template = new Template("Before\n{# line one\nline two\nline three #}\nAfter");

        var rendered = template.Render(null);

        Assert.AreEqual("Before\n\nAfter", rendered);
    }

    [TestMethod]
    public void MultipleCommentBlocksAreRemoved()
    {
        var template = new Template("A{# first #}B{#\nsecond\n#}C");

        var rendered = template.Render(null);

        Assert.AreEqual("ABC", rendered);
    }
}
