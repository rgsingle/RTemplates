using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    public partial class ExpressionParserTests
    {
        [TestMethod]
        [DataRow("var1", 0)]
        [DataRow("var2", true)]
        [DataRow("var3", 1.2345)]
        [DataRow("var2 || var4", true)]
        [DataRow("var3 + var5", 1.2345 + 2.0)]
        [DataRow("var6", "Hello World!")]
        [DataRow("var6 + var7", "Hello World! Hi!")]
        public void SimpleVariableTests(string expression, object value)
        {
            var variables = new Dictionary<string, object?>()
            {
                { "var1", 0 },
                { "var2", true },
                { "var3", 1.2345 },
                { "var4", false },
                { "var5", 2.0 },
                { "var6", "Hello World!" },
                { "var7", " Hi!" }
            };
            var parser = new ExpressionParser(expression, variables);
            var resultExpr = parser.Parse(null);

            Assert.IsNotNull(resultExpr, "Result Expression is null");

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.IsInstanceOfType(result, value.GetType());
            Assert.AreEqual(value, result, "Result doesn't match expected value");
        }
    }
}
