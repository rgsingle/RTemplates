using RTemplates.Dynamic;

namespace RTemplates.Tests.Dynamic;

[TestClass]
public class ExpressionParserFailureTests
{
    [TestMethod]
    [DataRow("missing")]
    [DataRow("true + false")]
    [DataRow("value.NoSuchMethod()")]
    [DataRow("value[true]")]
    [DataRow("(")]
    [DataRow("1 +")]
    [DataRow("value.")]
    [DataRow("value[")]
    public void InvalidExpressionsThrowExpressionParseException(string expression)
    {
        var variables = new Dictionary<string, object?>
        {
            ["value"] = "text"
        };

        Assert.ThrowsExactly<ExpressionParseException>(() =>
            new ExpressionParser(expression, variables).Parse(null));
    }

    [TestMethod]
    public void ExpressionMustMatchRequestedResultType()
    {
        Assert.ThrowsExactly<ExpressionParseException>(() =>
            new ExpressionParser("\"text\"", null).Parse(typeof(int)));
    }

    [TestMethod]
    [DataRow("-1u")]
    [DataRow("999999999999999999999999")]
    public void InvalidIntegerLiteralsThrowExpressionParseException(string expression)
    {
        Assert.ThrowsExactly<ExpressionParseException>(() =>
            new ExpressionParser(expression, null).Parse(null));
    }

    [TestMethod]
    public void InvalidRealLiteralThrowsExpressionParseException()
    {
        Assert.ThrowsExactly<ExpressionParseException>(() =>
            NumberParser.ParseRealLiteral(0, "not-a-real", false));
    }

    [TestMethod]
    public void EmptyCharacterLiteralThrowsExpressionParseException()
    {
        Assert.ThrowsExactly<ExpressionParseException>(() =>
            new ExpressionParser("''", null).Parse(null));
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("abc", 0)]
    [DataRow("\"unclosed", 3)]
    [DataRow("\"\\q\"", 0)]
    public void InvalidStringLiteralsThrowExpressionParseException(string text, int position)
    {
        Assert.ThrowsExactly<ExpressionParseException>(() =>
            StringParser.ParseStringAndUnescape(text, position));
    }
}
