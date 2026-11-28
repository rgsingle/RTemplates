using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RDocs.Tests.Dynamic
{
    public partial class ExpressionParserTests
    {
        [TestMethod]
        [DataRow("ulong.MaxValue", ulong.MaxValue)]
        [DataRow("char.MinValue", char.MinValue)]
        [DataRow("sbyte.MaxValue", sbyte.MaxValue)]
        [DataRow("var1.Length", 11)]
        [DataRow("var1[0]", 'H')]
        public void SimpleMemberAccessTests(string expression, object value)
        {
            var parser = new ExpressionParser(expression, new Dictionary<string, object?>()
            {
                { "var1", "Hello World" }
            });

            var resultExpr = parser.Parse(null);

            Assert.IsNotNull(resultExpr, "Result Expression is null");

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.IsInstanceOfType(result, value.GetType());
            Assert.AreEqual(value, result, "Result doesn't match expected value");
        }

        [TestMethod]
        [DataRow("var1.ToUpper()", "HELLO WORLD")]
        [DataRow("var1.Substring(0, 2)", "He")]
        [DataRow("var1.Substring(6)", "World")]
        [DataRow("var1.IndexOf('W')", 6)]
        [DataRow("var1.IndexOf(\"World\")", 6)]
        public void SimpleFunctionCallAccessTests(string expression, object value)
        {
            var parser = new ExpressionParser(expression, new Dictionary<string, object?>()
            {
                { "var1", "Hello World" }
            });

            var resultExpr = parser.Parse(null);

            Assert.IsNotNull(resultExpr, "Result Expression is null");

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.IsInstanceOfType(result, value.GetType());
            Assert.AreEqual(value, result, "Result doesn't match expected value");
        }

    }
}
