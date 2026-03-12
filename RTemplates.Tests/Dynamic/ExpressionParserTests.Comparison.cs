using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    public partial class ExpressionParserTests
    {
        [TestMethod]
        [DataRow("5 == 5", true)]
        [DataRow("5 == 6", false)]
        [DataRow("5 != 5", false)]
        [DataRow("5 != 6", true)]
        [DataRow("5 > 5", false)]
        [DataRow("5 > 4", true)]
        [DataRow("5 < 5", false)]
        [DataRow("5 < 6", true)]
        [DataRow("5 >= 5", true)]
        [DataRow("5 >= 6", false)]
        [DataRow("5 <= 5", true)]
        [DataRow("5 <= 4", false)]
        public void SimpleIntegerComparisonTests(string expression, object value)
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
        [DataRow("5 == 5.0", true)]
        [DataRow("5.0 != 5", false)]
        [DataRow("5 > 5.0", false)]
        [DataRow("5 > 4.0", true)]
        [DataRow("5 < 5.0", false)]
        [DataRow("5 < 6.0", true)]
        [DataRow("5 >= 5.0", true)]
        [DataRow("5 >= 6.0", false)]
        [DataRow("5 <= 5.0", true)]
        [DataRow("5 <= 4.0", false)]
        public void MismatchTypeIntegerComparisonTests(string expression, object value)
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
