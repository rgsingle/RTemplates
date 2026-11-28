using RTemplates.Core;
using RTemplates.Dynamic;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicValidationTests
{
    [TestMethod]
    [DataRow("UnknownStatement.txt")]
    [DataRow("UnterminatedStatement.txt")]
    [DataRow("UnterminatedExpression.txt")]
    [DataRow("UnterminatedComment.txt")]
    [DataRow("MissingEndIf.txt")]
    [DataRow("InvalidForEachIndex.txt")]
    [DataRow("ForEachIndexCollision.txt")]
    [DataRow("ForEachDefaultIndexCollision.txt")]
    [DataRow("RepeatedElse.txt")]
    [DataRow("ElseIfAfterElse.txt")]
    [DataRow("InvalidIncludeMappings.txt")]
    [DataRow("DuplicateIncludeTargets.txt")]
    [DataRow("MissingForEnd.txt")]
    [DataRow("MissingForeachEnd.txt")]
    [DataRow("UnexpectedStatement.txt")]
    public void InvalidTemplateSyntaxThrowsTemplateParseException(string templateFile)
    {
        Assert.ThrowsExactly<TemplateParseException>(() =>
            CoreTemplateFixture.Load("Validation", templateFile));
    }

    [TestMethod]
    public void MissingIncludedTemplateThrowsFileNotFoundException()
    {
        Assert.ThrowsExactly<FileNotFoundException>(() =>
            CoreTemplateFixture.Load("Validation", "MissingIncludeFile.txt"));
    }

    [TestMethod]
    public void TemplateConstructorRejectsNullPath()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new Template(null!));
    }

    [TestMethod]
    public void TemplateConstructorRejectsMissingFile()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.txt");

        Assert.ThrowsExactly<FileNotFoundException>(() => new Template(missingPath));
    }

    [TestMethod]
    public void ForEachRequiresCollectionVariable()
    {
        var template = CoreTemplateFixture.Load("Validation", "MissingForeachCollection.txt");

        Assert.ThrowsExactly<KeyNotFoundException>(() => template.Render(null));
    }

    [TestMethod]
    public void ForEachRequiresArrayCollection()
    {
        var template = CoreTemplateFixture.Load("Validation", "ForEachNonArray.txt");
        var context = new Dictionary<string, object?>
        {
            ["items"] = "not an array"
        };

        Assert.ThrowsExactly<InvalidOperationException>(() => template.Render(context));
    }

    [TestMethod]
    public void ForUpperBoundMustBeInteger()
    {
        var template = CoreTemplateFixture.Load("Validation", "ForNonIntegerBound.txt");
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = true
        };

        Assert.ThrowsExactly<ExpressionParseException>(() => template.Render(context));
    }

    [TestMethod]
    public void IfConditionMustBeBoolean()
    {
        var template = CoreTemplateFixture.Load("Validation", "IfNonBooleanCondition.txt");
        var context = new Dictionary<string, object?>
        {
            ["enabled"] = "yes"
        };

        Assert.ThrowsExactly<ExpressionParseException>(() => template.Render(context));
    }
}
