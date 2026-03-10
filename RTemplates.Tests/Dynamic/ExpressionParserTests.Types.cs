using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    public partial class ExpressionParserTests
    {
        [TestMethod]
        [DataRow("\"Hello\" + \" World! \" + 52", "Hello World! 52")]
        [DataRow("\"Hello\" + \" World! \" + 52.1", "Hello World! 52.1")]
        public void SimpleToStringConcatTests(string expression, object value)
        {
            var parser = new ExpressionParser(expression, null);
            var resultExpr = parser.Parse(null);

            Assert.IsNotNull(resultExpr, "Result Expression is null");

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.IsInstanceOfType(result, value.GetType());
            Assert.AreEqual(value, result, "Result doesn't match expected value");
        }

        [TestMethod]
        [DataRow("5 + 5.0", 10.0)]
        [DataRow("10.0 - 5", 5.0)]
        [DataRow("10 - 5.0", 5.0)]
        [DataRow("10.0 * 5", 50.0)]
        [DataRow("10 / 5.0", 2.0)]
        [DataRow("10 % 5.0", 0.0)]
        public void SimpleMathTypesTests(string expression, object value)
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
