using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicIncludeStatementTests
{
    [TestMethod]
    public void IncludeRendersStaticSubtemplateContent()
    {
        var template = CoreTemplateFixture.Load("Include", "StaticInclude.txt");

        var rendered = template.Render(null);

        Assert.AreEqual($"Header{Environment.NewLine}Included static content{Environment.NewLine}Footer", rendered);
    }

    [TestMethod]
    public void IncludeResolvesStaticSubtemplateRelativeToSubfolder()
    {
        var template = CoreTemplateFixture.Load("Include", "StaticSubfolderInclude.txt");

        var rendered = template.Render(null);

        Assert.AreEqual($"Top{Environment.NewLine}Static content from subfolder{Environment.NewLine}Bottom", rendered);
    }

    [TestMethod]
    public void IncludePassesTheCurrentContextToSubtemplate()
    {
        var template = CoreTemplateFixture.Load("Include", "PassContext.txt");
        var context = new Dictionary<string, object?>
        {
            ["name"] = "Ada",
            ["city"] = "London",
            ["unused"] = "still available"
        };

        var rendered = template.Render(context);

        Assert.AreEqual("BeforeAda from LondonAfter", rendered);
    }

    [TestMethod]
    public void IncludeCanSelectAndRenameVariablesForSubtemplate()
    {
        var template = CoreTemplateFixture.Load("Include", "RenameVariables.txt");
        var context = new Dictionary<string, object?>
        {
            ["name"] = "Ada",
            ["city"] = "London",
            ["unused"] = "not passed"
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Ada lives in London", rendered);
        Assert.IsTrue(context.ContainsKey("name"));
        Assert.IsFalse(context.ContainsKey("displayName"));
    }

    [TestMethod]
    public void IncludeCanBeUsedInsideIfStatement()
    {
        var template = CoreTemplateFixture.Load("Include", "ConditionalInclude.txt");
        var context = new Dictionary<string, object?>
        {
            ["showDetails"] = true,
            ["name"] = "Ada",
            ["city"] = "London"
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Ada from London", rendered);
    }

    [TestMethod]
    public void IncludeCanBeUsedInsideForEachStatement()
    {
        var template = CoreTemplateFixture.Load("Include", "LoopInclude.txt");
        var context = new Dictionary<string, object?>
        {
            ["values"] = new[] { 1, 2, 3 }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[1][2][3]", rendered);
    }

    [TestMethod]
    public void IncludePassesCurrentForEachIterationToSubtemplate()
    {
        var template = CoreTemplateFixture.Load("Include", "LoopPassesIteration.txt");
        var context = new Dictionary<string, object?>
        {
            ["people"] = new[] { "Ada", "Grace", "Linus" }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Hello, Ada!Hello, Grace!Hello, Linus!", rendered);
    }

    [TestMethod]
    public void IncludeRequiresMappedSourceVariablesToExist()
    {
        var template = CoreTemplateFixture.Load("Include", "RenameVariables.txt");

        var exception = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(new Dictionary<string, object?>
        {
            ["name"] = "Ada"
        }));
        Assert.IsInstanceOfType<KeyNotFoundException>(exception.InnerException);
    }

    /// <summary>
    /// Rejects a transitive include cycle while compiling the source graph.
    /// </summary>
    [TestMethod]
    public void IncludeCycleIsRejectedDuringCompilation()
    {
        var entryPath = CoreTemplateFixture.GetTemplatePath("Include", "IncludeCycleEntry.txt");

        var exception = Assert.ThrowsExactly<InvalidOperationException>(() => new Template(entryPath));

        StringAssert.Contains(exception.Message, "circular template reference");
    }

}
