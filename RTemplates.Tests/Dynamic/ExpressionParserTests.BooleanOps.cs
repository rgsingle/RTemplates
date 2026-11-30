using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    public partial class ExpressionParserTests
    {
        /// <summary>
        /// Verifies logical operators skip unsafe operands only when the result is already known.
        /// </summary>
        [TestMethod]
        [DataRow("false && numbers[5] > 0", false)]
        [DataRow("true || numbers[5] > 0", true)]
        [DataRow("true && numbers[0] > 0", true)]
        [DataRow("false || numbers[0] > 0", true)]
        public void LogicalOperatorsShortCircuitIndexedOperands(string expression, bool expected)
        {
            var parser = new ExpressionParser(expression, new Dictionary<string, object?> { ["numbers"] = new[] { 1 } });
            var result = Expression.Lambda<Func<bool>>(parser.Parse(null)).Compile()();

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        [DataRow("true && true", true)]
        [DataRow("true && false", false)]
        [DataRow("false && true", false)]
        [DataRow("false && false", false)]
        [DataRow("true || true", true)]
        [DataRow("true || false", true)]
        [DataRow("false || true", true)]
        [DataRow("false || false", false)]
        public void SimpleBooleanOperationTests(string expression, object value)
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
        [DataRow("!true", false)]
        [DataRow("!false", true)]
        [DataRow("true && !true", false)]
        [DataRow("false || !false", true)]

        public void SimpleNegationTests(string expression, object value)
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
