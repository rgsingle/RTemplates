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
        using var files = new TestFiles();
        var template = files.Template("{% EMIT HTML VALUE value %}");
        Assert.AreEqual("&lt;tag a=&quot;x&quot;&gt;&#39;&amp;amp;", template.Render(Context("<tag a=\"x\">'&amp;")));
    }

    /// <summary>
    /// Verifies Markdown punctuation, HTML, and entity input cannot become inline syntax.
    /// </summary>
    [TestMethod]
    public void MarkdownEncodesInlineText()
    {
        using var files = new TestFiles();
        var template = files.Template("{% EMIT MARKDOWN VALUE value %}");
        Assert.AreEqual("\\[x\\]\\(url\\) &lt;b&gt;&amp;amp\\; \\\\ \\* \\\"",
            template.Render(Context("[x](url) <b>&amp; \\ * \"")));
    }

    /// <summary>
    /// Verifies every ASCII CommonMark punctuation character is escaped or encoded.
    /// </summary>
    [TestMethod]
    public void MarkdownEncodesAllAsciiPunctuation()
    {
        using var files = new TestFiles();
        var template = files.Template("{% EMIT MARKDOWN VALUE value %}");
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
        using var files = new TestFiles();
        var template = files.Template("{% EMIT MARKDOWN VALUE value %}");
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
            using var files = new TestFiles();
            var template = files.Template("{{ value }}|{% EMIT FORMAT \"N2\" VALUE value %}|{% EMIT FORMAT \"O\" VALUE date %}");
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
        using var files = new TestFiles();
        var template = files.Template("{% EMIT FORMAT \"\" VALUE value %}");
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
        using var files = new TestFiles();
        var template = files.Template("{% EMIT HTML FORMAT \"0'<'\" VALUE value %}|{% EMIT MARKDOWN FORMAT \"0'['\" VALUE value %}|{% EMIT FORMAT \"0\\\"x\\\"\" VALUE value %}");
        Assert.AreEqual("2&lt;|2\\[|2x", template.Render(Context(2)));
    }

    /// <summary>
    /// Verifies unsupported types, nulls and invalid format strings fail visibly.
    /// </summary>
    [TestMethod]
    public void InvalidFormattingAndNullFailWithSource()
    {
        using var files = new TestFiles();
        var template = files.Template("{% EMIT FORMAT \"N2\" VALUE value %}");
        foreach (var value in new object[] { "2024-01-02", true, DayOfWeek.Monday, new CustomFormattable() })
        {
            var error = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(Context(value)));
            Assert.IsInstanceOfType<InvalidOperationException>(error.InnerException);
            StringAssert.Contains(error.Message, "does not support type");
            StringAssert.Contains(error.Message, "entry.txt:1:1");
        }
        var nullError = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(Context(null)));
        Assert.IsInstanceOfType<InvalidOperationException>(nullError.InnerException);
        var invalid = files.Template("{% EMIT FORMAT \"Q\" VALUE value %}");
        var formatError = Assert.ThrowsExactly<TemplateRenderException>(() => invalid.Render(Context(2)));
        StringAssert.Contains(formatError.Message, "entry.txt:1:1");
        Assert.IsInstanceOfType<FormatException>(formatError.InnerException);
        Assert.IsInstanceOfType<FormatException>(formatError.InnerException.InnerException);
    }

    /// <summary>
    /// Verifies invalid modifiers and malformed format strings fail during compilation.
    /// </summary>
    [TestMethod]
    [DataRow("{% EMIT VALUE value %}")]
    [DataRow("{% EMIT HTML VALUE %}")]
    [DataRow("{% EMIT HTML MARKDOWN VALUE value %}")]
    [DataRow("{% EMIT FORMAT \"N2\" HTML VALUE value %}")]
    [DataRow("{% EMIT FORMAT \"N2\" FORMAT \"N2\" VALUE value %}")]
    [DataRow("{% EMIT HTML FORMAT N2 VALUE value %}")]
    [DataRow("{% EMIT FORMAT \"N2 VALUE value %}")]
    [DataRow("{% EMIT FORMAT \"\\q\" VALUE value %}")]
    [DataRow("{% EMIT FORMAT \"N2\"VALUE value %}")]
    public void InvalidSyntaxHasSourceLocation(string source)
    {
        using var files = new TestFiles();
        var error = Assert.ThrowsExactly<TemplateParseException>(() => files.Template("\n" + source));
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
        using var files = new TestFiles();
        var counter = new Counter();
        var template = files.Template("{{ 1 | 2 }}|{% EMIT HTML VALUE flag || other %}|{% EMIT HTML VALUE counter.Next(\"VALUE, |\") %}");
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
        using var files = new TestFiles();
        files.Write("child.txt", "{% EMIT HTML VALUE item %}");
        var template = files.Template(
            "{% DEFINE \"item\" WITH value %}{% EMIT MARKDOWN VALUE value %}{% ENDDEFINE %}" +
            "{% FOREACH item IN items %}{% INCLUDE \"child.txt\" %}{% CALL \"item\" WITH item AS value %}{% ENDFOREACH %}");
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

    /// <summary>
    /// Owns the temporary source files used by a test.
    /// </summary>
    private sealed class TestFiles : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"RTemplates.Emit.{Guid.NewGuid():N}");

        /// <summary>Creates an isolated directory for the template graph.</summary>
        public TestFiles() => Directory.CreateDirectory(_directory);

        /// <summary>Writes an entry template and compiles it.</summary>
        public Template Template(string source) => new(Write("entry.txt", source));

        /// <summary>Writes a template source within the isolated directory.</summary>
        public string Write(string name, string source)
        {
            var path = Path.Combine(_directory, name);
            File.WriteAllText(path, source);
            return path;
        }

        /// <summary>Removes the test's isolated directory.</summary>
        public void Dispose() => Directory.Delete(_directory, recursive: true);
    }
}
