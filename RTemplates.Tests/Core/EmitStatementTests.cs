using System.Globalization;
using RTemplates.Core;

namespace RTemplates.Tests.Core;

/// <summary>
/// Exercises explicit formatting and context-specific output encoding.
/// </summary>
[TestClass]
public sealed class EmitStatementTests
{
    /// <summary>
    /// Verifies HTML encoding is applied once to untrusted output text.
    /// </summary>
    [TestMethod]
    public void HtmlEncodesSpecialCharactersAndExistingEntities()
    {
        var template = Fixture("html");
        Assert.AreEqual("&lt;tag a=&quot;x&quot;&gt;&#39;&amp;amp;", template.Render(Context("<tag a=\"x\">'&amp;")));
    }

    /// <summary>
    /// Verifies Markdown punctuation, HTML, and entity input cannot become inline syntax.
    /// </summary>
    [TestMethod]
    public void MarkdownEncodesInlineText()
    {
        var template = Fixture("markdown");
        Assert.AreEqual("\\[x\\]\\(url\\) &lt;b&gt;&amp;amp\\; \\\\ \\* \\\"",
            template.Render(Context("[x](url) <b>&amp; \\ * \"")));
    }

    /// <summary>
    /// Verifies every ASCII CommonMark punctuation character is escaped or encoded.
    /// </summary>
    [TestMethod]
    public void MarkdownEncodesAllAsciiPunctuation()
    {
        var template = Fixture("markdown");
        Assert.AreEqual(
            "\\!\\\"\\#\\$\\%&amp;\\'\\(\\)\\*\\+\\,\\-\\.\\/\\:\\;&lt;\\=&gt;\\?\\@\\[\\\\\\]\\^\\_\\`\\{\\|\\}\\~",
            template.Render(Context("!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~")));
    }

    /// <summary>
    /// Verifies Markdown refuses multiline and control-character input.
    /// </summary>
    [TestMethod]
    [DataRow("\n")]
    [DataRow("\r")]
    [DataRow("\t")]
    [DataRow("\u0000")]
    [DataRow("\u2028")]
    [DataRow("\u2029")]
    public void MarkdownRejectsControlsAndLineSeparators(string value)
    {
        var template = Fixture("markdown");
        var error = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(Context(value)));
        Assert.IsInstanceOfType<InvalidOperationException>(error.InnerException);
        StringAssert.Contains(error.Message, "control or line separator");
        StringAssert.Contains(error.Message, "entry.txt:1:1");
    }

    /// <summary>
    /// Verifies invariant formatting does not alter legacy rendering or ambient culture.
    /// </summary>
    [TestMethod]
    [DataRow("en-US", "1.25")]
    [DataRow("de-DE", "1,25")]
    public void FormatUsesInvariantCulture(string cultureName, string legacy)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            var template = Fixture("culture");
            var result = template.Render(new Dictionary<string, object?>
            {
                ["value"] = 1.25m,
                ["date"] = new DateTime(2024, 2, 3, 4, 5, 6, DateTimeKind.Utc)
            });
            Assert.AreEqual($"{legacy}|1.25|2024-02-03T04:05:06.0000000Z", result);
            Assert.AreEqual(cultureName, CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>
    /// Verifies supported primitive and date/time types use their invariant CLR formats.
    /// </summary>
    [TestMethod]
    public void FormatSupportsNumericAndDateTimeTypes()
    {
        var template = Fixture("primitive");
        object[] values =
        {
            (sbyte)-1, (byte)1, (short)-2, (ushort)2, -3, 3u, -4L, 4UL,
            1.5f, 1.5d, 1.5m, new DateTime(2024, 1, 2),
            new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)),
            new DateOnly(2024, 1, 2), new TimeOnly(3, 4, 5), TimeSpan.FromMinutes(90)
        };
        foreach (var value in values)
        {
            var expected = ((IFormattable)value).ToString("", CultureInfo.InvariantCulture);
            Assert.AreEqual(expected, template.Render(Context(value)), value.GetType().Name);
        }
    }

    /// <summary>
    /// Verifies formatting happens before encoding and quoted literal escapes are interpreted.
    /// </summary>
    [TestMethod]
    public void FormatPrecedesEncoding()
    {
        var template = Fixture("precedence");
        Assert.AreEqual("2&lt;|2\\[|2x", template.Render(Context(2)));
    }

    /// <summary>
    /// Verifies unsupported types, nulls and invalid format strings fail visibly.
    /// </summary>
    [TestMethod]
    public void InvalidFormattingAndNullFailWithSource()
    {
        var template = Fixture("numeric");
        foreach (var value in new object[] { "2024-01-02", true, DayOfWeek.Monday, new CustomFormattable() })
        {
            var error = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(Context(value)));
            Assert.IsInstanceOfType<InvalidOperationException>(error.InnerException);
            StringAssert.Contains(error.Message, "does not support type");
            StringAssert.Contains(error.Message, "entry.txt:1:1");
        }
        var nullError = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(Context(null)));
        Assert.IsInstanceOfType<InvalidOperationException>(nullError.InnerException);
        var invalid = Fixture("invalid-format");
        var formatError = Assert.ThrowsExactly<TemplateRenderException>(() => invalid.Render(Context(2)));
        StringAssert.Contains(formatError.Message, "entry.txt:1:1");
        Assert.IsInstanceOfType<FormatException>(formatError.InnerException);
        Assert.IsInstanceOfType<FormatException>(formatError.InnerException.InnerException);
    }

    /// <summary>
    /// Verifies invalid modifiers and malformed format strings fail during compilation.
    /// </summary>
    [TestMethod]
    [DataRow("missing-modifier")]
    [DataRow("missing-value")]
    [DataRow("duplicate-encoding")]
    [DataRow("wrong-order")]
    [DataRow("duplicate-format")]
    [DataRow("unquoted-format")]
    [DataRow("unterminated-format")]
    [DataRow("invalid-escape")]
    [DataRow("missing-space")]
    public void InvalidSyntaxHasSourceLocation(string name)
    {
        var error = Assert.ThrowsExactly<TemplateParseException>(() => Fixture(name));
        Assert.AreEqual(1, error.Position);
        Assert.AreEqual(2, error.Line);
        Assert.AreEqual(1, error.Column);
        StringAssert.Contains(error.SourcePath!, "entry.txt");
    }

    /// <summary>
    /// Verifies expression operators, keyword-looking strings, and single evaluation.
    /// </summary>
    [TestMethod]
    public void ExpressionsRemainIntactAndAreEvaluatedOnce()
    {
        var counter = new Counter();
        var template = Fixture("expressions");
        var result = template.Render(new Dictionary<string, object?>
        {
            ["flag"] = false,
            ["other"] = true,
            ["counter"] = counter
        });
        Assert.AreEqual("3|True|VALUE, |", result);
        Assert.AreEqual(1, counter.Calls);
    }

    /// <summary>
    /// Verifies emitted output respects loop, include and definition scopes.
    /// </summary>
    [TestMethod]
    public void EmitUsesNestedScopes()
    {
        var template = Fixture("nested");
        Assert.AreEqual("&lt;\\&lt;\\\\", template.Render(new Dictionary<string, object?> { ["items"] = new[] { "<\\" } }));
    }

    /// <summary>
    /// Supplies a non-numeric custom formattable for rejection.
    /// </summary>
    private sealed class CustomFormattable : IFormattable
    {
        /// <summary>Returns a value if incorrectly passed through the formatter.</summary>
        public string ToString(string? format, IFormatProvider? formatProvider) => "custom";
    }

    /// <summary>
    /// Counts invocations of a context object's method.
    /// </summary>
    public sealed class Counter
    {
        public int Calls { get; private set; }

        /// <summary>Returns the argument while counting calls.</summary>
        public string Next(string value)
        {
            Calls++;
            return value;
        }
    }

    /// <summary>Creates a context for a single value.</summary>
    private static Dictionary<string, object?> Context(object? value) => new() { ["value"] = value };

    /// <summary>Loads an isolated checked-in template graph.</summary>
    private static Template Fixture(string name) =>
        CoreTemplateFixture.Load(Path.Combine("Emit", name), "entry.txt");
}
