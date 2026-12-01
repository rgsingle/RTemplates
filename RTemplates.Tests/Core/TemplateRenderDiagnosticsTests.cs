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
    [DataRow("case-01.txt")]
    [DataRow("case-02.txt")]
    [DataRow("case-03.txt")]
    [DataRow("case-04.txt")]
    [DataRow("case-05.txt")]
    [DataRow("case-06.txt")]
    [DataRow("case-07.txt")]
    [DataRow("case-08.txt")]
    [DataRow("case-09.txt")]
    [DataRow("case-10.txt")]
    [DataRow("case-11.txt")]
    public void ExpressionParseErrorsMapBackToTheExactSource(string fileName)
    {
        var path = Fixture("Expression", fileName);
        var source = File.ReadAllText(path);
        var exception = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(path).Render(null));
        var inner = exception.InnerException as ExpressionParseException;
        Assert.IsNotNull(inner);
        AssertLocation(exception.Location, path, source, source.IndexOf('@') + 1);
        StringAssert.Contains(exception.Message, inner.Message);
    }

    /// <summary>
    /// Locates EMIT evaluation errors inside the expression and preserves include and call frames.
    /// </summary>
    [TestMethod]
    public void EmitFailuresPreserveExpressionLocationAndRuntimeFrames()
    {
        const string leafSource = "prefix\r\n{% EMIT HTML VALUE   data[\"missing\"] %}";
        var leaf = Fixture("EmitFailuresPreserveExpressionLocationAndRuntimeFrames", "leaf.txt");
        var library = Fixture("EmitFailuresPreserveExpressionLocationAndRuntimeFrames", "library.txt");
        var entry = Fixture("EmitFailuresPreserveExpressionLocationAndRuntimeFrames", "entry.txt");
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

    /// <summary>
    /// Attributes formatting and encoding errors to their statement while retaining their causes.
    /// </summary>
    [TestMethod]
    [DataRow("case-01.txt", 2, typeof(FormatException))]
    [DataRow("case-02.txt", "date", typeof(InvalidOperationException))]
    [DataRow("case-03.txt", "\n", typeof(InvalidOperationException))]
    public void EmitOutputFailuresPointToTheirStatement(string fileName, object value, Type cause)
    {
        var path = Fixture("EmitOutput", fileName);
        var source = File.ReadAllText(path);
        var exception = Assert.ThrowsExactly<TemplateRenderException>(() =>
            new Template(path).Render(new Dictionary<string, object?> { ["value"] = value }));
        Assert.AreEqual(cause, exception.InnerException?.GetType());
        AssertLocation(exception.Location, path, source, source.IndexOf("{%", StringComparison.Ordinal));
    }

    /// <summary>
    /// Locates FOREACH evaluation failures at the collection expression and retains frames.
    /// </summary>
    [TestMethod]
    public void ForEachExpressionsReportSourceAndRuntimeFrames()
    {
        const string childSource = "prefix\r\n{%   FOREACH x IN  data[\"missing\"] INDEX n %}x{% ENDFOREACH %}";
        var child = Fixture("ForEachExpressionsReportSourceAndRuntimeFrames", "child.txt");
        var entry = Fixture("ForEachExpressionsReportSourceAndRuntimeFrames", "entry.txt");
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

    /// <summary>
    /// Checks UTF-16 columns and positions at the end of an incomplete expression.
    /// </summary>
    [TestMethod]
    public void ExpressionParserRelativePositionIsPreservedAndTranslated()
    {
        const string source = "head\r\n\U0001F600 prefix {{ 1 + }}";
        var path = Fixture("ExpressionParserRelativePositionIsPreservedAndTranslated", "entry.txt");
        var original = Assert.ThrowsExactly<ExpressionParseException>(() => new ExpressionParser(" 1 + ", null).Parse(null));

        var exception = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(path).Render(null));
        var inner = exception.InnerException as ExpressionParseException;
        Assert.IsNotNull(inner);
        Assert.AreEqual(original.Position, inner.Position);
        Assert.AreEqual(original.Message, inner.Message);
        AssertLocation(exception.Location, path, source, source.IndexOf("{{", StringComparison.Ordinal) + 2 + original.Position);
    }

    /// <summary>
    /// Ensures a failure inside an imported definition captures only actual call and include frames.
    /// </summary>
    [TestMethod]
    public void NestedIncludesAndImportedCallsReportActualRuntimeChain()
    {
        var leaf = Fixture("NestedIncludesAndImportedCallsReportActualRuntimeChain", "leaf.txt");
        var library = Fixture("NestedIncludesAndImportedCallsReportActualRuntimeChain", "library.txt");
        var child = Fixture("NestedIncludesAndImportedCallsReportActualRuntimeChain", "child.txt");
        var entry = Fixture("NestedIncludesAndImportedCallsReportActualRuntimeChain", "entry.txt");
        var exception = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(null));

        AssertLocation(exception.Location, leaf, File.ReadAllText(leaf), File.ReadAllText(leaf).IndexOf('@') + 1);
        Assert.IsInstanceOfType<ExpressionParseException>(exception.InnerException);
        Assert.AreEqual(3, exception.Frames.Select(frame => frame.Kind).Count());
        AssertFrame(exception.Frames[0], "INCLUDE", child, entry, 2, 1);
        AssertFrame(exception.Frames[1], "CALL", "p", child, 2, 1);
        AssertFrame(exception.Frames[2], "INCLUDE", leaf, library, 1, 17);
    }

    /// <summary>
    /// Checks that call argument and definition default failures retain their distinct origins.
    /// </summary>
    [TestMethod]
    public void CallFailuresIdentifyCallerArgumentsAndImportedDefaults()
    {
        var librarySource = "{% DEFINE \"p\" WITH x = @ %}x{% ENDDEFINE %}";
        var library = Fixture("CallFailuresIdentifyCallerArgumentsAndImportedDefaults", "library.txt");
        var entrySource = "{% IMPORT \"library.txt\" %}{% CALL \"p\" WITH @ AS x %}";
        var entry = Fixture("CallFailuresIdentifyCallerArgumentsAndImportedDefaults", "entry.txt");
        var argument = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(null));
        AssertLocation(argument.Location, entry, entrySource, entrySource.IndexOf('@') + 1);
        AssertFrame(argument.Frames.Single(), "CALL", "p", entry, 1, entrySource.IndexOf("{% CALL", StringComparison.Ordinal) + 1);

        entrySource = "{% IMPORT \"library.txt\" %}{% CALL \"p\" %}";
        entry = Fixture("CallFailuresIdentifyCallerArgumentsAndImportedDefaults", "entry-2.txt");
        var defaultFailure = Assert.ThrowsExactly<TemplateRenderException>(() => new Template(entry).Render(null));
        AssertLocation(defaultFailure.Location, library, librarySource, librarySource.IndexOf('@') + 1);
        AssertFrame(defaultFailure.Frames.Single(), "CALL", "p", entry, 1, entrySource.IndexOf("{% CALL", StringComparison.Ordinal) + 1);
    }

    /// <summary>
    /// Checks projected include and FOREACH failures are attributed without changing their causes.
    /// </summary>
    [TestMethod]
    public void StatementFailuresRetainCausesAndRelevantLocations()
    {
        var child = Fixture("StatementFailuresRetainCausesAndRelevantLocations", "child.txt");
        const string source = "{% INCLUDE \"child.txt\" WITH present, missing AS target %}";
        var path = Fixture("StatementFailuresRetainCausesAndRelevantLocations", "entry.txt");
        var exception = Assert.ThrowsExactly<TemplateRenderException>(() =>
            new Template(path).Render(new Dictionary<string, object?> { ["present"] = 1 }));
        Assert.IsInstanceOfType<KeyNotFoundException>(exception.InnerException);
        AssertLocation(exception.Location, path, source, source.IndexOf("missing", StringComparison.Ordinal));
        AssertFrame(exception.Frames.Single(), "INCLUDE", child, path, 1, 1);

        const string loop = "{% FOREACH x IN items %}x{% ENDFOREACH %}";
        path = Fixture("StatementFailuresRetainCausesAndRelevantLocations", "entry-2.txt");
        var template = new Template(path);
        var missing = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(null));
        Assert.IsInstanceOfType<KeyNotFoundException>(missing.InnerException);
        AssertLocation(missing.Location, path, loop, 0);
        var wrongType = Assert.ThrowsExactly<TemplateRenderException>(() =>
            template.Render(new Dictionary<string, object?> { ["items"] = "not an array" }));
        Assert.IsInstanceOfType<InvalidOperationException>(wrongType.InnerException);
    }

    /// <summary>
    /// Checks runtime exceptions use expression starts and do not leak frames between renders.
    /// </summary>
    [TestMethod]
    public async Task EvaluationFailuresAreIsolatedAcrossConcurrentRenders()
    {
        const string childSource = "value: {{ 1 / divisor }}";
        var child = Fixture("EvaluationFailuresAreIsolatedAcrossConcurrentRenders", "child.txt");
        var entry = Fixture("EvaluationFailuresAreIsolatedAcrossConcurrentRenders", "entry.txt");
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

    /// <summary>
    /// Keeps exceptions thrown by user evaluation distinct from expression parser positions.
    /// </summary>
    [TestMethod]
    public void UserEvaluationExceptionsUseTheExpressionStartAndCancellationIsNotWrapped()
    {
        const string source = "{{ value.Result }}";
        var path = Fixture("UserEvaluationExceptionsUseTheExpressionStartAndCancellationIsNotWrapped", "entry.txt");
        var template = new Template(path);
        var context = new Dictionary<string, object?> { ["value"] = new ThrowingValue() };
        var exception = Assert.ThrowsExactly<TemplateRenderException>(() => template.Render(context));
        Assert.IsInstanceOfType<ExpressionParseException>(exception.InnerException);
        AssertLocation(exception.Location, path, source, 2);

        context["value"] = new CancelledValue();
        Assert.ThrowsExactly<OperationCanceledException>(() => template.Render(context));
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

    /// <summary>Resolves a checked-in diagnostic template.</summary>
    private static string Fixture(string group, string name) =>
        CoreTemplateFixture.GetTemplatePath(Path.Combine("Diagnostics", group), name);
}
