using RTemplates.Dynamic;

namespace RTemplates.Tests.Dynamic
{
    [TestClass]
    public class StringParserTests
    {
        [TestMethod]
        [DataRow(@"""Hello World!""", "Hello World!")]
        [DataRow(@"""Hello \""World\""!""", "Hello \"World\"!")]
        public void SuccessTests(string input, string expected)
        {
            var result = StringParser.ParseStringAndUnescape(input, 0);

            Assert.AreEqual(expected, result, "Result doesn't match expected value");
        }

        [TestMethod]
        public void SingleQuotedStringAndEscapedNewlineAreParsed()
        {
            Assert.AreEqual("A", StringParser.ParseStringAndUnescape("'A'", 0));
            Assert.AreEqual("Line\nbreak", StringParser.ParseStringAndUnescape("\"Line\\nbreak\"", 0));
        }

        /// <summary>
        /// Checks single-quoted escapes and rejects mismatched quote delimiters.
        /// </summary>
        [TestMethod]
        public void SingleQuotedEscapeIsUnescapedAndMismatchedQuotesFail()
        {
            Assert.AreEqual("can't", StringParser.ParseStringAndUnescape("'can\\'t'", 0));
            Assert.ThrowsExactly<ExpressionParseException>(() =>
                StringParser.ParseStringAndUnescape("'text\"", 0));
        }
    }
}
