using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    [TestClass]
    public partial class ExpressionParserTests
    {
        [TestMethod]
        [DataRow("\"Hello World!\"", "Hello World!")]
        [DataRow("\"Hello \\\"World\\\"!\"", "Hello \"World\"!")]
        [DataRow("5", 5)]
        [DataRow("5.0", 5.0)]
        [DataRow("5.0f", 5.0f)]
        [DataRow("-5", -5)]
        [DataRow("-5.0", -5.0)]
        [DataRow("-5.0f", -5.0f)]
        [DataRow("0x5", 0x5)]
        [DataRow("-0x5", -0x5)]
        [DataRow("0x5ul", 0x5ul)]
        [DataRow("-0x5l", (long)-0x5)]
        public void ConstantExpressionTests(string expression, object value)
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
        [DataRow("\"Hello\" + \" World!\"", "Hello World!")]
        public void StringConcatTests(string expression, object value)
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
        [DataRow("5 + 5", 5 + 5)]
        [DataRow("5 - 5", 5 - 5)]
        [DataRow("5 - 10", 5 - 10)]
        public void AdditionTests(string expression, object value)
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
        [DataRow("5 * 5", 5 * 5)]
        [DataRow("5.0 * 5.0", 5.0 * 5.0)]
        [DataRow("5.0 / 2.0", 5.0 / 2.0)]
        [DataRow("50 % 15", 50 % 15)]
        public void ArithmeticTests(string expression, object value)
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
        [DataRow("5 << 5", 5 << 5)]
        [DataRow("10 >> 1", 10 >> 1)]
        [DataRow("5 << 10 >> 5", 5 << 10 >> 5)]
        public void ShiftTests(string expression, object value)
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
