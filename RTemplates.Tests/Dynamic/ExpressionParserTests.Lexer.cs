using RTemplates.Dynamic;

namespace RDocs.Tests.Dynamic;

public partial class ExpressionParserTests
{
    [TestMethod]
    public void InvalidTokenReportsItsSourcePosition()
    {
        var exception = Assert.ThrowsExactly<ExpressionParseException>(
            () => new ExpressionParser("1 + #", null).Parse(null));

        Assert.AreEqual(4, exception.Position);
    }
}
