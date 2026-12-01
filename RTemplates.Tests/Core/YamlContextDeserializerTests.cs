namespace RTemplates.Tests.Core;

/// <summary>
/// Verifies YAML data deserialization independently of the CLI and renderer.
/// </summary>
[TestClass]
public class YamlContextDeserializerTests
{
    /// <summary>
    /// Verifies mappings, sequences, comments, quoted values, Unicode, and CLR scalar types.
    /// </summary>
    [TestMethod]
    public void LoadConvertsNestedCollectionsAndScalarTypes()
    {
        var result = Load("collections.yaml");

        var person = (Dictionary<string, object?>)result["person"]!;
        Assert.AreEqual("Ada: # café", person["name"]);
        Assert.AreEqual("it's ready", person["quote"]);
        Assert.AreEqual("line\nΩ", person["escaped"]);
        Assert.AreEqual("plain", person["note"]);
        Assert.AreEqual(7, person["count"]);
        Assert.AreEqual(2147483648L, person["large"]);
        Assert.AreEqual(1.25m, person["amount"]);
        Assert.AreEqual(1e100, person["enormous"]);
        Assert.IsTrue((bool)person["active"]!);
        Assert.IsFalse((bool)person["inactive"]!);
        Assert.IsNull(person["missing"]);
        Assert.IsNull(person["other"]);
        Assert.IsNull(person["empty"]);
        Assert.AreEqual(0, ((Dictionary<string, object?>)person["emptyMapping"]!).Count);

        var steps = (object?[])result["steps"]!;
        Assert.AreEqual("draft", steps[0]);
        var item = (Dictionary<string, object?>)steps[1]!;
        Assert.AreEqual("publish", item["name"]);
        Assert.IsTrue((bool)item["done"]!);
        CollectionAssert.AreEqual(Array.Empty<object?>(), (object?[])steps[2]!);
    }

    /// <summary>
    /// Verifies an empty mapping is valid at the document root.
    /// </summary>
    [TestMethod]
    public void LoadAcceptsEmptyRootMapping()
    {
        Assert.AreEqual(0, Load("empty-root.yaml").Count);
    }

    /// <summary>
    /// Verifies block scalar folding, indentation, chomping, and end-of-file handling.
    /// </summary>
    [TestMethod]
    [DataRow("block-01.yaml", "alpha\nbeta\n")]
    [DataRow("block-02.yaml", "alpha\nbeta")]
    [DataRow("block-03.yaml", "alpha\nbeta\n\n")]
    [DataRow("block-04.yaml", "alpha")]
    [DataRow("block-05.yaml", "alpha")]
    [DataRow("block-06.yaml", "alpha")]
    [DataRow("block-07.yaml", "")]
    [DataRow("block-08.yaml", "\n\n")]
    [DataRow("block-09.yaml", "\n\n")]
    [DataRow("block-10.yaml", "alpha beta\ngamma\n")]
    [DataRow("block-11.yaml", "alpha\n\nbeta\n\n")]
    [DataRow("block-12.yaml", "alpha\n  indented\nbeta")]
    [DataRow("block-13.yaml", "alpha\n\n  indented\nbeta\n")]
    [DataRow("block-14.yaml", "  indented\nplain")]
    [DataRow("block-15.yaml", "# literal: text  \ncafé")]
    [DataRow("block-16.yaml", "\tindented with a tab")]
    public void LoadParsesBlockScalars(string fileName, string expected)
    {
        var result = Load(fileName);

        Assert.AreEqual(expected, result["value"]);
    }

    /// <summary>
    /// Verifies block scalars in nested mappings and sequences and CRLF normalization.
    /// </summary>
    [TestMethod]
    public void LoadParsesNestedBlockScalars()
    {
        var result = Load("nested-crlf.yaml");

        var section = (Dictionary<string, object?>)result["section"]!;
        var steps = (object?[])result["steps"]!;
        var item = (Dictionary<string, object?>)steps[1]!;
        Assert.AreEqual("first second", section["text"]);
        Assert.AreEqual("one\ntwo", steps[0]);
        Assert.AreEqual("café: # intact", item["note"]);
        Assert.AreEqual("a: # b", result["quoted"]);
        Assert.AreEqual("it's: # fine", result["after"]);
    }

    /// <summary>
    /// Verifies malformed and unsupported YAML reports its source location.
    /// </summary>
    [TestMethod]
    [DataRow("invalid-01.yaml", "line 1, column 9", "Invalid block scalar header")]
    [DataRow("invalid-02.yaml", "line 1, column 10", "Invalid block scalar header")]
    [DataRow("invalid-03.yaml", "line 1, column 10", "Invalid block scalar header")]
    [DataRow("invalid-04.yaml", "line 2, column 2", "Block scalar content")]
    [DataRow("invalid-05.yaml", "line 3, column 3", "Block scalar content")]
    [DataRow("invalid-06.yaml", "line 2, column 1", "leading blank line")]
    [DataRow("invalid-07.yaml", "line 2, column 2", "Block scalar content")]
    [DataRow("invalid-08.yaml", "line 2, column 8", "Invalid block scalar header")]
    [DataRow("invalid-09.yaml", "line 1, column 8", "Flow collections")]
    [DataRow("invalid-10.yaml", "line 1, column 8", "Flow collections")]
    [DataRow("invalid-11.yaml", "line 1, column 8", "Flow collections")]
    [DataRow("invalid-12.yaml", "line 1, column 8", "Tags, anchors, aliases")]
    [DataRow("invalid-13.yaml", "line 1, column 8", "Tags, anchors, aliases")]
    [DataRow("invalid-14.yaml", "line 1, column 8", "Tags, anchors, aliases")]
    [DataRow("invalid-15.yaml", "line 2, column 1", "Unexpected indentation")]
    [DataRow("invalid-16.yaml", "line 2, column 1", "Duplicate mapping key")]
    [DataRow("invalid-17.yaml", "line 1, column 8", "Unterminated quoted scalar")]
    [DataRow("invalid-18.yaml", "line 1, column 1", "Mapping keys must be strings")]
    [DataRow("invalid-19.yaml", "line 1, column 1", "Tabs cannot be used")]
    [DataRow("invalid-20.yaml", "line 1, column 1", "top-level YAML value")]
    [DataRow("invalid-21.yaml", "line 1, column 1", "document is empty")]
    [DataRow("invalid-22.yaml", "line 1, column 8", "Non-finite numbers")]
    [DataRow("invalid-23.yaml", "line 1, column 12", "Invalid single-quoted scalar")]
    public void LoadRejectsInvalidYamlWithSourceLocation(string fileName, string location, string message)
    {
        var error = Assert.ThrowsExactly<FormatException>(() => Load(fileName));

        StringAssert.Contains(error.Message, "YAML data file");
        StringAssert.Contains(error.Message, ".yaml");
        StringAssert.Contains(error.Message, location);
        StringAssert.Contains(error.Message, message);
    }

    /// <summary>Loads a checked-in YAML input.</summary>
    private static Dictionary<string, object?> Load(string fileName) =>
        YamlContextDeserializer.Load(CoreTemplateFixture.GetTemplatePath("Yaml", fileName));
}
