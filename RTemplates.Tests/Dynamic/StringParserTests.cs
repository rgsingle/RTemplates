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
    }
}
