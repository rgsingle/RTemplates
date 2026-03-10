using RTemplates.Dynamic;
using System.Linq.Expressions;

namespace RTemplates.Tests.Dynamic
{
    [TestClass]
    public class NumberParserTests
    {
        [TestMethod]
        [DataRow("1", 1)]
        [DataRow("-1", -1)]
        [DataRow("0x01", 1)]
        [DataRow("-0x01", -1)]
        [DataRow("0x01l", (long)1)]
        [DataRow("-0x01l", (long)-1)]
        [DataRow("0x01L", (long)1)]
        [DataRow("-0x01L", (long)-1)]
        [DataRow("0x01u", (uint)1)]
        [DataRow("0x01ul", (ulong)1)]
        [DataRow("0x01U", (uint)1)]
        [DataRow("0x01Ul", (ulong)1)]
        [DataRow("0b01", (int)1)]
        [DataRow("-0b01", (int)-1)]
        [DataRow("0b000000000000000000000000000000001", (long)1)]
        [DataRow("-0b000000000000000000000000000000001", (long)-1)]
        public void IntegerSuccessTests(string expression, object value)
        {
            var resultExpr = NumberParser.ParseIntegerLiteral(0, expression);

            Assert.IsInstanceOfType<ConstantExpression>(resultExpr);

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.AreEqual(result, value, "Result doesn't match expected value");
        }

        [TestMethod]
        [DataRow("1.0", 'f', 1.0f)]
        [DataRow("-1.0", 'f', -1.0f)]
        [DataRow("1.0", 'd', 1.0d)]
        [DataRow("-1.0", 'd', -1.0d)]
        public void RealSuccessTests(string expression, char qualifier, object value)
        {
            var resultExpr = NumberParser.ParseRealLiteral(0, expression + qualifier, true);
            var resultExpr2 = NumberParser.ParseRealLiteral(0, expression, false, qualifier);

            Assert.IsInstanceOfType<ConstantExpression>(resultExpr);
            Assert.IsInstanceOfType<ConstantExpression>(resultExpr2);

            var result = Expression.Lambda(resultExpr).Compile().DynamicInvoke();
            var result2 = Expression.Lambda(resultExpr2).Compile().DynamicInvoke();

            Assert.IsNotNull(result, "Result is null");
            Assert.AreEqual(result, value, "Result doesn't match expected value");
            Assert.IsNotNull(result2, "Result is null");
            Assert.AreEqual(result2, value, "Result doesn't match expected value");
        }
    }
}
