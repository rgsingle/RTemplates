using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    public partial class ExpressionParserTests
    {
        [TestMethod]
        [DataRow("0x01 & 0x02", 0x00)]
        [DataRow("0x01 | 0x02", 0x03)]
        public void SimpleBinaryOperationTests(string expression, object value)
        {
            var parser = new ExpressionParser(expression, null);
            var resultExpr = parser.Parse(null);

            Assert.IsNotNull(resultExpr, "Result Expression is null");

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.IsInstanceOfType(result, value.GetType());
            Assert.AreEqual(value, result, "Result doesn't match expected value");
        }
    }
}
