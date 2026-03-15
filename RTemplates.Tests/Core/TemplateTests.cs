using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class TemplateTests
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

        Assert.AreEqual(@"Hello World!
            
            This is a template.
            This is more of a template.", rendered);
    }
}
