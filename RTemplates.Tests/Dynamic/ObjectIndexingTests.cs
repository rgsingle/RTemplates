using System.Linq.Expressions;
using RTemplates.Dynamic;

namespace RTemplates.Tests.Dynamic;

/// <summary>
/// Exercises chained indexing when intermediate values are typed as object.
/// </summary>
[TestClass]
public class ObjectIndexingTests
{
    /// <summary>
    /// Resolves dictionaries and arrays using their runtime types.
    /// </summary>
    [TestMethod]
    public void ChainedObjectIndexingHandlesDictionariesAndArrays()
    {
        var root = new Dictionary<string, object?>
        {
            ["outer"] = new Dictionary<string, object?>
            {
                ["entries"] = new object?[]
                {
                    new Dictionary<string, object?> { ["steps"] = new[] { "build", "ship" } }
                },
                ["list"] = new List<string> { "list value" }
            }
        };

        var result = Evaluate("root[\"outer\"][\"entries\"][0][\"steps\"]", root);

        CollectionAssert.AreEqual(new[] { "build", "ship" }, (Array)result!);
        Assert.AreEqual("list value", Evaluate("root[\"outer\"][\"list\"][0]", root));
    }

    /// <summary>
    /// Ensures a runtime receiver and index expression are each evaluated once.
    /// </summary>
    [TestMethod]
    public void ObjectIndexingEvaluatesReceiverAndIndexOnce()
    {
        var probe = new IndexProbe();
        var variables = new Dictionary<string, object?> { ["probe"] = probe };
        var expression = new ExpressionParser("probe.GetValues()[probe.NextIndex()]", variables).Parse(null);

        var result = Expression.Lambda<Func<object?>>(Expression.Convert(expression, typeof(object))).Compile()();

        Assert.AreEqual("value", result);
        Assert.AreEqual(1, probe.ReceiverCalls);
        Assert.AreEqual(1, probe.IndexCalls);
    }

    /// <summary>
    /// Reuses runtime index signatures without retaining old receivers or argument values.
    /// </summary>
    [TestMethod]
    public void RuntimeIndexingUsesCurrentValuesAndSelectsOverloads()
    {
        var root = new Dictionary<string, object?>
        {
            ["indexer"] = new OverloadedIndexer("first"),
            ["key"] = 1
        };
        const string expression = "root[\"indexer\"][root[\"key\"]]";

        Assert.AreEqual("first:int:1", Evaluate(expression, root));
        root["indexer"] = new OverloadedIndexer("second");
        root["key"] = 2;
        Assert.AreEqual("second:int:2", Evaluate(expression, root));
        root["key"] = "name";
        Assert.AreEqual("second:string:name", Evaluate(expression, root));
        root["key"] = null;
        Assert.AreEqual("second:string:null", Evaluate(expression, root));
    }

    /// <summary>
    /// Shares accessors safely when the same runtime signature is evaluated concurrently.
    /// </summary>
    [TestMethod]
    public void RuntimeIndexingSupportsConcurrentReceivers()
    {
        Parallel.For(0, 64, index =>
        {
            var root = new Dictionary<string, object?>
            {
                ["indexer"] = new ConcurrentIndexer(index),
                ["key"] = index
            };
            Assert.AreEqual(index * 2, Evaluate("root[\"indexer\"][root[\"key\"]]", root));
        });
    }

    /// <summary>
    /// Reports invalid runtime receivers and indexes rather than returning a value.
    /// </summary>
    [TestMethod]
    public void ObjectIndexingPropagatesFailures()
    {
        var root = new Dictionary<string, object?>
        {
            ["null"] = null,
            ["scalar"] = 42,
            ["array"] = new[] { 1 },
            ["dictionary"] = new Dictionary<string, object?>()
        };

        Assert.ThrowsExactly<InvalidOperationException>(() => Evaluate("root[\"null\"][0]", root));
        Assert.ThrowsExactly<ExpressionParseException>(() => Evaluate("root[\"scalar\"][0]", root));
        Assert.ThrowsExactly<ExpressionParseException>(() => Evaluate("root[\"array\"][\"bad\"]", root));
        Assert.ThrowsExactly<IndexOutOfRangeException>(() => Evaluate("root[\"array\"][1]", root));
        Assert.ThrowsExactly<KeyNotFoundException>(() => Evaluate("root[\"dictionary\"][\"missing\"]", root));
    }

    /// <summary>
    /// Evaluates a parsed expression against a root dictionary.
    /// </summary>
    private static object? Evaluate(string text, Dictionary<string, object?> root)
    {
        var parsed = new ExpressionParser(text, new Dictionary<string, object?> { ["root"] = root }).Parse(null);
        return Expression.Lambda<Func<object?>>(Expression.Convert(parsed, typeof(object))).Compile()();
    }

    /// <summary>
    /// Supplies a counted object-valued array and index.
    /// </summary>
    public sealed class IndexProbe
    {
        public int ReceiverCalls { get; private set; }
        public int IndexCalls { get; private set; }

        /// <summary>
        /// Returns a counted array receiver.
        /// </summary>
        public object GetValues()
        {
            ReceiverCalls++;
            return new[] { "value" };
        }

        /// <summary>
        /// Returns a counted index.
        /// </summary>
        public int NextIndex()
        {
            IndexCalls++;
            return 0;
        }
    }

    /// <summary>
    /// Provides distinguishable overloaded indexers for runtime type resolution.
    /// </summary>
    public sealed class OverloadedIndexer
    {
        private readonly string _name;

        /// <summary>
        /// Initializes the label returned from each indexer.
        /// </summary>
        public OverloadedIndexer(string name) => _name = name;

        public string this[int index] => $"{_name}:int:{index}";
        public string this[string? index] => $"{_name}:string:{index ?? "null"}";
    }

    /// <summary>
    /// Exposes receiver-specific data through an integer indexer.
    /// </summary>
    public sealed class ConcurrentIndexer
    {
        private readonly int _value;

        /// <summary>
        /// Initializes the receiver-specific value.
        /// </summary>
        public ConcurrentIndexer(int value) => _value = value;

        public int this[int index] => _value + index;
    }
}
