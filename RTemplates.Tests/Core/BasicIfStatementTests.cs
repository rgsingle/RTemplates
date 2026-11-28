using RTemplates.Core;

namespace RTemplates.Tests.Core;

[TestClass]
public class BasicIfStatementTests
{
    [TestMethod]
    [DataRow(true, "Included")]
    [DataRow(false, "")]
    public void IfStatementConditionallyIncludesTemplate(bool condition, string expected)
    {
        var template = new Template("Before{% IF enabled %}Included{% ENDIF %}After");
        var context = new Dictionary<string, object>
        {
            ["enabled"] = condition
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Before" + expected + "After", rendered);
    }

    [TestMethod]
    [DataRow("age >= 18", 20, "Adult")]
    [DataRow("age >= 18", 16, "")]
    public void IfStatementUsesExpressionParserForCondition(string expression, int age, string expected)
    {
        var template = new Template("{% IF " + expression + " %}" + expected + "{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["age"] = age
        };

        var rendered = template.Render(context);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void IfStatementSupportsElse()
    {
        var template = new Template("{% IF enabled %}Enabled{% ELSE %}Disabled{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["enabled"] = false
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Disabled", rendered);
    }

    [TestMethod]
    public void IfStatementSupportsNestedIf()
    {
        var template = new Template("{% IF outer %}{% IF inner %}Both{% ELSE %}Outer only{% ENDIF %}{% ELSE %}Neither{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["outer"] = true,
            ["inner"] = true
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Both", rendered);
    }

    [TestMethod]
    public void IfStatementSupportsElseIf()
    {
        var template = new Template("{% IF score >= 90 %}A{% ELSEIF score >= 80 %}B{% ELSEIF score >= 70 %}C{% ELSE %}F{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["score"] = 85
        };

        var rendered = template.Render(context);

        Assert.AreEqual("B", rendered);
    }

    [TestMethod]
    public void IfStatementElseIfFallsThroughToElse()
    {
        var template = new Template("{% IF score >= 90 %}A{% ELSEIF score >= 80 %}B{% ELSE %}F{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["score"] = 60
        };

        var rendered = template.Render(context);

        Assert.AreEqual("F", rendered);
    }

    [TestMethod]
    [DataRow("if")]
    [DataRow("else")]
    [DataRow("elseif")]
    [DataRow("endif")]
    public void StatementKeywordsAreCaseSensitive(string keyword)
    {
        var templateText = keyword switch
        {
            "if" => "{% if true %}text{% endif %}",
            "else" => "{% IF true %}text{% else %}fallback{% ENDIF %}",
            "elseif" => "{% IF false %}text{% elseif true %}fallback{% ENDIF %}",
            "endif" => "{% IF true %}text{% endif %}",
            _ => throw new ArgumentOutOfRangeException(nameof(keyword))
        };

        try
        {
            _ = new Template(templateText);
            Assert.Fail("A case-sensitive statement keyword should throw.");
        }
        catch (TemplateParseException)
        {
        }
    }

    [TestMethod]
    [DataRow(true, "Header\n\n  Included\n\nFooter")]
    [DataRow(false, "Header\n\nFooter")]
    public void IfStatementWorksAcrossMultipleLines(bool enabled, string expected)
    {
        var template = new Template("Header\n{% IF enabled %}\n  Included\n{% ENDIF %}\nFooter");
        var context = new Dictionary<string, object>
        {
            ["enabled"] = enabled
        };

        var rendered = template.Render(context);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void ElseIfStatementWorksAcrossMultipleLines()
    {
        var template = new Template(
            "{% IF score >= 90 %}\nA\n" +
            "{% ELSEIF score >= 80 %}\nB\n" +
            "{% ELSE %}\nF\n" +
            "{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["score"] = 85
        };

        var rendered = template.Render(context);

        Assert.AreEqual("\nB\n", rendered);
    }

    [TestMethod]
    public void IfStatementCanIncludeExpressions()
    {
        var template = new Template("{% IF enabled %}Total: {{subtotal + tax}}{% ENDIF %}");
        var context = new Dictionary<string, object>
        {
            ["enabled"] = true,
            ["subtotal"] = 25,
            ["tax"] = 5
        };

        var rendered = template.Render(context);

        Assert.AreEqual("Total: 30", rendered);
    }
}
