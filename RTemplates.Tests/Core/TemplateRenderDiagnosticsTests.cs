using RTemplates.Core;
using RTemplates.Dynamic;

namespace RTemplates.Tests.Core;

/// <summary>
/// Exercises source attribution and runtime chains for rendering failures.
/// </summary>
[TestClass]
public sealed class TemplateRenderDiagnosticsTests
{
    /// <summary>
    /// Checks expression offsets after statement trimming and argument splitting.
    /// </summary>
    [TestMethod]
    [DataRow("head\r\n{{ \r\n @ }}")]
    [DataRow("{%  IF   @ %}x{% ENDIF %}")]
    [DataRow("{% IF false %}x{%  ELSEIF   @ %}y{% ENDIF %}")]
    [DataRow("{%  FOR i IN   @ %}x{% ENDFOR %}")]
    [DataRow("{%  FOREACH x IN   @ INDEX n %}x{% ENDFOREACH %}")]
    [DataRow("{% DEFINE \"p\" WITH a, b %}x{% ENDDEFINE %}{% CALL \"p\" WITH 1 AS a,   @ AS b %}")]
    [DataRow("{% DEFINE \"p\" WITH a, b %}x{% ENDDEFINE %}{% CALL \"p\" WITH \"x,y\" AS a, @ AS b %}")]
    [DataRow("{% DEFINE \"p\" WITH a = 1, b =   @ %}x{% ENDDEFINE %}{% CALL \"p\" %}")]
    [DataRow("head\r\n{%   EMIT  HTML   VALUE   @ %}")]
    [DataRow("{% EMIT FORMAT \"VALUE\" VALUE @ %}")]
    [DataRow("{% EMIT HTML FORMAT \"0\" VALUE 1 + @ %}")]
    public void ExpressionParseErrorsMapBackToTheExactSource(string source)
    {
        var directory = CreateDirectory();
        try
        {
            var path = Write(directory, "entry.txt", source);
            var exception = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(path).Render(null));
            var inner = exception.InnerException as ExpressionParseException;
            Assert.IsNotNull(inner);
            AssertLocation(exception.Location, path, source, source.IndexOf('@') + 1);
            StringAssert.Contains(exception.Message, inner.Message);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Locates EMIT evaluation errors inside the expression and preserves include and call frames.
    /// </summary>
    [TestMethod]
    public void EmitFailuresPreserveExpressionLocationAndRuntimeFrames()
    {
        var directory = CreateDirectory();
        try
        {
            const string leafSource = "prefix\r\n{% EMIT HTML VALUE   data[\"missing\"] %}";
            var leaf = Write(directory, "leaf.txt", leafSource);
            var library = Write(directory, "library.txt", "{% DEFINE \"p\" WITH data %}{% INCLUDE \"leaf.txt\" %}{% ENDDEFINE %}");
            var entry = Write(directory, "entry.txt", "{% IMPORT \"library.txt\" %}\n{% CALL \"p\" WITH data %}");
            var values = new Dictionary<string, object?> { ["data"] = new Dictionary<string, object?>() };

            var missing = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(values));
            Assert.IsInstanceOfType<KeyNotFoundException>(missing.InnerException);
            AssertLocation(missing.Location, leaf, leafSource, leafSource.IndexOf("data", StringComparison.Ordinal));
            Assert.HasCount(2, missing.Frames);
            AssertFrame(missing.Frames[0], "CALL", "p", entry, 2, 1);
            AssertFrame(missing.Frames[1], "INCLUDE", leaf, library, 1, 27);

            values["data"] = new Dictionary<string, object?> { ["missing"] = null };
            var nullValue = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(values));
            Assert.IsInstanceOfType<InvalidOperationException>(nullValue.InnerException);
            AssertLocation(nullValue.Location, leaf, leafSource, leafSource.IndexOf("data", StringComparison.Ordinal));
            Assert.HasCount(2, nullValue.Frames);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Attributes formatting and encoding errors to their statement while retaining their causes.
    /// </summary>
    [TestMethod]
    [DataRow("{% EMIT FORMAT \"Q\" VALUE value %}", 2, typeof(FormatException))]
    [DataRow("{% EMIT FORMAT \"N2\" VALUE value %}", "date", typeof(InvalidOperationException))]
    [DataRow("{% EMIT MARKDOWN VALUE value %}", "\n", typeof(InvalidOperationException))]
    public void EmitOutputFailuresPointToTheirStatement(string statement, object value, Type cause)
    {
        var directory = CreateDirectory();
        try
        {
            var source = "prefix\r\n " + statement;
            var path = Write(directory, "entry.txt", source);
            var exception = Assert.ThrowsExactly<TemplateRenderException>(() =>
                new Template(path).Render(new Dictionary<string, object?> { ["value"] = value }));
            Assert.AreEqual(cause, exception.InnerException?.GetType());
            AssertLocation(exception.Location, path, source, source.IndexOf("{%", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Locates FOREACH evaluation failures at the collection expression and retains frames.
    /// </summary>
    [TestMethod]
    public void ForEachExpressionsReportSourceAndRuntimeFrames()
    {
        var directory = CreateDirectory();
        try
        {
            const string childSource = "prefix\r\n{%   FOREACH x IN  data[\"missing\"] INDEX n %}x{% ENDFOREACH %}";
            var child = Write(directory, "child.txt", childSource);
            var entry = Write(directory, "entry.txt", "{% INCLUDE \"child.txt\" %}");
            var template = new Template(entry);
            var values = new Dictionary<string, object?> { ["data"] = new Dictionary<string, object?>() };

            var missing = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(values));
            Assert.IsInstanceOfType<KeyNotFoundException>(missing.InnerException);
            AssertLocation(missing.Location, child, childSource, childSource.IndexOf("data", StringComparison.Ordinal));
            AssertFrame(missing.Frames.Single(), "INCLUDE", child, entry, 1, 1);

            values["data"] = new Dictionary<string, object?> { ["missing"] = null };
            var nullValue = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(values));
            Assert.IsInstanceOfType<InvalidOperationException>(nullValue.InnerException);
            AssertLocation(nullValue.Location, child, childSource, childSource.IndexOf("data", StringComparison.Ordinal));
            AssertFrame(nullValue.Frames.Single(), "INCLUDE", child, entry, 1, 1);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Checks UTF-16 columns and positions at the end of an incomplete expression.
    /// </summary>
    [TestMethod]
    public void ExpressionParserRelativePositionIsPreservedAndTranslated()
    {
        var directory = CreateDirectory();
        try
        {
            const string source = "head\r\n\U0001F600 prefix {{ 1 + }}";
            var path = Write(directory, "entry.txt", source);
            var original = Assert.ThrowsExactly<ExpressionParseException>(() => new ExpressionParser(" 1 + ", null).Parse(null));

            var exception = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(path).Render(null));
            var inner = exception.InnerException as ExpressionParseException;
            Assert.IsNotNull(inner);
            Assert.AreEqual(original.Position, inner.Position);
            Assert.AreEqual(original.Message, inner.Message);
            AssertLocation(exception.Location, path, source, source.IndexOf("{{", StringComparison.Ordinal) + 2 + original.Position);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Ensures a failure inside an imported definition captures only actual call and include frames.
    /// </summary>
    [TestMethod]
    public void NestedIncludesAndImportedCallsReportActualRuntimeChain()
    {
        var directory = CreateDirectory();
        try
        {
            var leaf = Write(directory, "leaf.txt", "\r\n{{ @ }}");
            var library = Write(directory, "library.txt", "{% DEFINE \"p\" %}{% INCLUDE \"leaf.txt\" %}{% ENDDEFINE %}");
            var child = Write(directory, "child.txt", "\n{% CALL \"p\" %}");
            var entry = Write(directory, "entry.txt", "{% IMPORT \"library.txt\" %}\n{% INCLUDE \"child.txt\" %}");
            var exception = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(null));

            AssertLocation(exception.Location, leaf, File.ReadAllText(leaf), File.ReadAllText(leaf).IndexOf('@') + 1);
            Assert.IsInstanceOfType<ExpressionParseException>(exception.InnerException);
            Assert.AreEqual(3, exception.Frames.Select(frame => frame.Kind).Count());
            AssertFrame(exception.Frames[0], "INCLUDE", child, entry, 2, 1);
            AssertFrame(exception.Frames[1], "CALL", "p", child, 2, 1);
            AssertFrame(exception.Frames[2], "INCLUDE", leaf, library, 1, 17);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Checks that call argument and definition default failures retain their distinct origins.
    /// </summary>
    [TestMethod]
    public void CallFailuresIdentifyCallerArgumentsAndImportedDefaults()
    {
        var directory = CreateDirectory();
        try
        {
            var librarySource = "{% DEFINE \"p\" WITH x = @ %}x{% ENDDEFINE %}";
            var library = Write(directory, "library.txt", librarySource);
            var entrySource = "{% IMPORT \"library.txt\" %}{% CALL \"p\" WITH @ AS x %}";
            var entry = Write(directory, "entry.txt", entrySource);
            var argument = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(null));
            AssertLocation(argument.Location, entry, entrySource, entrySource.IndexOf('@') + 1);
            AssertFrame(argument.Frames.Single(), "CALL", "p", entry, 1, entrySource.IndexOf("{% CALL", StringComparison.Ordinal) + 1);

            entrySource = "{% IMPORT \"library.txt\" %}{% CALL \"p\" %}";
            Write(directory, "entry.txt", entrySource);
            var defaultFailure = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(null));
            AssertLocation(defaultFailure.Location, library, librarySource, librarySource.IndexOf('@') + 1);
            AssertFrame(defaultFailure.Frames.Single(), "CALL", "p", entry, 1, entrySource.IndexOf("{% CALL", StringComparison.Ordinal) + 1);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Checks projected include and FOREACH failures are attributed without changing their causes.
    /// </summary>
    [TestMethod]
    public void StatementFailuresRetainCausesAndRelevantLocations()
    {
        var directory = CreateDirectory();
        try
        {
            var child = Write(directory, "child.txt", "ok");
            const string source = "{% INCLUDE \"child.txt\" WITH present, missing AS target %}";
            var path = Write(directory, "entry.txt", source);
            var exception = Assert.ThrowsExactly<TemplateRenderException>(() =>
                new Template(path).Render(new Dictionary<string, object?> { ["present"] = 1 }));
            Assert.IsInstanceOfType<KeyNotFoundException>(exception.InnerException);
            AssertLocation(exception.Location, path, source, source.IndexOf("missing", StringComparison.Ordinal));
            AssertFrame(exception.Frames.Single(), "INCLUDE", child, path, 1, 1);

            const string loop = "{% FOREACH x IN items %}x{% ENDFOREACH %}";
            Write(directory, "entry.txt", loop);
            var template = new Template(path);
            var missing = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(null));
            Assert.IsInstanceOfType<KeyNotFoundException>(missing.InnerException);
            AssertLocation(missing.Location, path, loop, 0);
            var wrongType = Assert.ThrowsExactly<TemplateRenderException>(() =>
                template.Render(new Dictionary<string, object?> { ["items"] = "not an array" }));
            Assert.IsInstanceOfType<InvalidOperationException>(wrongType.InnerException);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Checks runtime exceptions use expression starts and do not leak frames between renders.
    /// </summary>
    [TestMethod]
    public async Task EvaluationFailuresAreIsolatedAcrossConcurrentRenders()
    {
        var directory = CreateDirectory();
        try
        {
            const string childSource = "value: {{ 1 / divisor }}";
            var child = Write(directory, "child.txt", childSource);
            var entry = Write(directory, "entry.txt", "{% INCLUDE \"child.txt\" %}");
            var template = new Template(entry);
            var tasks = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
                Assert.ThrowsExactly<TemplateRenderException>(() =>
                    template.Render(new Dictionary<string, object?> { ["divisor"] = 0 }))));
            var failures = await Task.WhenAll(tasks);
            foreach (var failure in failures)
            {
                Assert.IsInstanceOfType<DivideByZeroException>(failure.InnerException);
                AssertLocation(failure.Location, child, childSource, childSource.IndexOf("{{", StringComparison.Ordinal) + 2);
                AssertFrame(failure.Frames.Single(), "INCLUDE", child, entry, 1, 1);
            }

            Assert.AreEqual("value: 1", template.Render(new Dictionary<string, object?> { ["divisor"] = 1 }));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Keeps exceptions thrown by user evaluation distinct from expression parser positions.
    /// </summary>
    [TestMethod]
    public void UserEvaluationExceptionsUseTheExpressionStartAndCancellationIsNotWrapped()
    {
        var directory = CreateDirectory();
        try
        {
            const string source = "{{ value.Result }}";
            var path = Write(directory, "entry.txt", source);
            var template = new Template(path);
            var context = new Dictionary<string, object?> { ["value"] = new ThrowingValue() };
            var exception = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(context));
            Assert.IsInstanceOfType<ExpressionParseException>(exception.InnerException);
            AssertLocation(exception.Location, path, source, 2);

            context["value"] = new CancelledValue();
            Assert.ThrowsExactly<OperationCanceledException>(() => template.Render(context));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Supplies a user property that throws an expression-parser exception during evaluation.
    /// </summary>
    public sealed class ThrowingValue
    {
        /// <summary>
        /// Throws an exception whose position is unrelated to the template expression.
        /// </summary>
        public int Result => throw new ExpressionParseException("user failure", 5);
    }

    /// <summary>
    /// Supplies a user property that cancels evaluation.
    /// </summary>
    public sealed class CancelledValue
    {
        /// <summary>
        /// Cancels evaluation without converting cancellation to a template error.
        /// </summary>
        public int Result => throw new OperationCanceledException();
    }

    /// <summary>
    /// Asserts an absolute source position and its UTF-16 line and column.
    /// </summary>
    private static void AssertLocation(TemplateSourceLocation location, string path, string source, int offset)
    {
        Assert.AreEqual(Path.GetFullPath(path), location.SourcePath);
        Assert.AreEqual(offset, location.Offset);
        var prefix = source[..offset];
        Assert.AreEqual(prefix.Count(character => character == '\n') + 1, location.Line);
        Assert.AreEqual(offset - prefix.LastIndexOf('\n'), location.Column);
    }

    /// <summary>
    /// Asserts one runtime frame and its call-site location.
    /// </summary>
    private static void AssertFrame(TemplateRenderFrame frame, string kind, string target, string path, int line, int column)
    {
        Assert.AreEqual(kind, frame.Kind);
        Assert.AreEqual(target, frame.Target);
        Assert.AreEqual(Path.GetFullPath(path), frame.Location.SourcePath);
        Assert.AreEqual(line, frame.Location.Line);
        Assert.AreEqual(column, frame.Location.Column);
    }

    /// <summary>
    /// Creates a temporary directory for diagnostic fixtures.
    /// </summary>
    private static string CreateDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"RTemplates.Diagnostics.Tests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Writes a source file in the fixture directory.
    /// </summary>
    private static string Write(string directory, string name, string content)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
