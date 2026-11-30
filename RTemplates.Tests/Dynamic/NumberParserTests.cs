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

            Assert.AreEqual(value, result, "Result doesn't match expected value");
        }

        /// <summary>
        /// Checks integer literals retain their intended types at signed-width boundaries.
        /// </summary>
        [TestMethod]
        [DataRow("2147483647", typeof(int), 2147483647)]
        [DataRow("2147483648", typeof(uint), 2147483648u)]
        [DataRow("4294967295", typeof(uint), uint.MaxValue)]
        [DataRow("4294967296", typeof(long), 4294967296L)]
        [DataRow("-2147483648", typeof(int), int.MinValue)]
        [DataRow("-2147483649", typeof(long), -2147483649L)]
        [DataRow("-9223372036854775808", typeof(long), long.MinValue)]
        public void IntegerLiteralBoundariesPreserveTypeAndValue(string text, Type expectedType, object expected)
        {
            var expression = NumberParser.ParseIntegerLiteral(0, text);

            Assert.AreEqual(expectedType, expression.Type);
            Assert.AreEqual(expected, Expression.Lambda(expression).Compile().DynamicInvoke());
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

            Assert.AreEqual(value, result, "Result doesn't match expected value");
            Assert.AreEqual(value, result2, "Result doesn't match expected value");
        }

        [TestMethod]
        [DataRow("127", typeof(sbyte), (sbyte)127)]
        [DataRow("255", typeof(byte), (byte)255)]
        [DataRow("32767", typeof(short), (short)32767)]
        [DataRow("65535", typeof(ushort), (ushort)65535)]
        [DataRow("42", typeof(int), 42)]
        [DataRow("42", typeof(int?), 42)]
        [DataRow("4294967295", typeof(uint), uint.MaxValue)]
        [DataRow("9223372036854775807", typeof(long), long.MaxValue)]
        [DataRow("18446744073709551615", typeof(ulong), ulong.MaxValue)]
        [DataRow("1.5", typeof(float), 1.5f)]
        [DataRow("1.5", typeof(double), 1.5d)]
        public void ParseNumberSupportsNumericTypes(string text, Type type, object expected)
        {
            Assert.AreEqual(expected, NumberParser.ParseNumber(text, type));
        }

        [TestMethod]
        public void ParseNumberReturnsNullForInvalidOrUnsupportedValues()
        {
            Assert.IsNull(NumberParser.ParseNumber("not-a-number", typeof(int)));
            Assert.IsNull(NumberParser.ParseNumber("true", typeof(bool)));
            Assert.AreEqual(1.5m, NumberParser.ParseNumber("1.5", typeof(decimal)));
        }

        [TestMethod]
        public void NumericParsingUsesInvariantCulture()
        {
            var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("de-DE");

                var expression = new ExpressionParser("1.5", null).Parse(null);
                var result = Expression.Lambda(expression).Compile().DynamicInvoke();
                var singlePrecision = NumberParser.ParseRealLiteral(0, "1.5f", true);
                var decimalPrecision = NumberParser.ParseRealLiteral(0, "1.5m", true);

                Assert.AreEqual(1.5, result);
                Assert.AreEqual(1.5f, Expression.Lambda(singlePrecision).Compile().DynamicInvoke());
                Assert.AreEqual(1.5m, Expression.Lambda(decimalPrecision).Compile().DynamicInvoke());
                Assert.AreEqual(1.5, NumberParser.ParseNumber("1.5", typeof(double)));
                Assert.AreEqual(1.5m, NumberParser.ParseNumber("1.5", typeof(decimal)));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = originalCulture;
            }
        }
    }
}
