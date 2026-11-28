using RTemplates.Core;
using System.IO;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicIncludeStatementTests
{
    [TestMethod]
    public void IncludeRendersStaticSubtemplateContent()
    {
        var template = LoadTemplate("StaticInclude.txt");

        var rendered = template.Render(null);

        Assert.AreEqual($"Header{Environment.NewLine}Included static content{Environment.NewLine}Footer", rendered);
    }

    [TestMethod]
    public void IncludeResolvesStaticSubtemplateRelativeToSubfolder()
    {
        var template = LoadTemplate("StaticSubfolderInclude.txt");

        var rendered = template.Render(null);

        Assert.AreEqual($"Top{Environment.NewLine}Static content from subfolder{Environment.NewLine}Bottom", rendered);
    }

    [TestMethod]
    public void IncludePassesTheCurrentContextToSubtemplate()
    {
        var template = LoadTemplate("PassContext.txt");
        var context = new Dictionary<string, object>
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
        var template = LoadTemplate("RenameVariables.txt");
        var context = new Dictionary<string, object>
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
        var template = LoadTemplate("ConditionalInclude.txt");
        var context = new Dictionary<string, object>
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
        var template = LoadTemplate("LoopInclude.txt");
        var context = new Dictionary<string, object>
        {
            ["values"] = new[] { 1, 2, 3 }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("[1][2][3]", rendered);
    }

    [TestMethod]
    public void IncludePassesCurrentForEachIterationToSubtemplate()
    {
        var template = LoadTemplate("LoopPassesIteration.txt");
        var context = new Dictionary<string, object>
        {
            ["people"] = new[] { "Ada", "Grace", "Linus" }
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Hello, Ada!Hello, Grace!Hello, Linus!", rendered);
    }

    [TestMethod]
    public void IncludeRequiresMappedSourceVariablesToExist()
    {
        var template = LoadTemplate("RenameVariables.txt");

        Assert.ThrowsExactly<KeyNotFoundException>(() => template.Render(new Dictionary<string, object>
        {
            ["name"] = "Ada"
        }));
    }

    private static Template LoadTemplate(string fileName)
    {
        var templatePath = Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            "Core",
            "Include",
            fileName);
        return new Template(templatePath);
    }
}
