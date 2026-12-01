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
        var result = Load(
            "# comment\nperson:\n  name: \"Ada: # café\" # comment\n  quote: 'it''s ready'\n  escaped: \"line\\n\\u03a9\"\n" +
            "  note: plain # comment\n  count: 7\n  large: 2147483648\n  amount: 1.25\n" +
            "  enormous: 1e100\n  active: TRUE\n  inactive: false\n  missing: null\n  other: ~\n" +
            "  empty:\n  emptyMapping: {}\nsteps:\n  - draft\n  - name: publish\n    done: true\n  - []\n");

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
        Assert.AreEqual(0, Load("{}\n").Count);
    }

    /// <summary>
    /// Verifies block scalar folding, indentation, chomping, and end-of-file handling.
    /// </summary>
    [TestMethod]
    [DataRow("|", "  alpha\n  beta\n", "alpha\nbeta\n")]
    [DataRow("|-", "  alpha\n  beta\n\n", "alpha\nbeta")]
    [DataRow("|+", "  alpha\n  beta\n\n", "alpha\nbeta\n\n")]
    [DataRow("|", "  alpha", "alpha")]
    [DataRow("|-", "  alpha", "alpha")]
    [DataRow("|+", "  alpha", "alpha")]
    [DataRow("|", "", "")]
    [DataRow("|+", "\n\n", "\n\n")]
    [DataRow("|+", "  \n    \n", "\n\n")]
    [DataRow(">", "  alpha\n  beta\n\n  gamma\n", "alpha beta\ngamma\n")]
    [DataRow(">+", "  alpha\n\n\n  beta\n\n", "alpha\n\nbeta\n\n")]
    [DataRow(">-", "  alpha\n    indented\n  beta\n", "alpha\n  indented\nbeta")]
    [DataRow(">", "  alpha\n\n    indented\n  beta\n", "alpha\n\n  indented\nbeta\n")]
    [DataRow("|2-", "    indented\n  plain\n", "  indented\nplain")]
    [DataRow("|-2", "  # literal: text  \n  café\n", "# literal: text  \ncafé")]
    [DataRow("|2-", "  \tindented with a tab\n", "\tindented with a tab")]
    public void LoadParsesBlockScalars(string header, string body, string expected)
    {
        var result = Load($"value: {header} # header comment\n{body}");

        Assert.AreEqual(expected, result["value"]);
    }

    /// <summary>
    /// Verifies block scalars in nested mappings and sequences and CRLF normalization.
    /// </summary>
    [TestMethod]
    public void LoadParsesNestedBlockScalars()
    {
        var result = Load(
            "section:\r\n  text: >-\r\n    first\r\n    second\r\n" +
            "steps:\r\n  - |-\r\n    one\r\n    two\r\n  - note: |2-\r\n      café: # intact\r\n" +
            "quoted: \"a: # b\" # comment\r\nafter: 'it''s: # fine'\r\n");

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
    [DataRow("value: |0\n  text\n", "line 1, column 9", "Invalid block scalar header")]
    [DataRow("value: |++\n  text\n", "line 1, column 10", "Invalid block scalar header")]
    [DataRow("value: >2x\n  text\n", "line 1, column 10", "Invalid block scalar header")]
    [DataRow("value: |2\n text\n", "line 2, column 2", "Block scalar content")]
    [DataRow("value: |\n    first\n  second\n", "line 3, column 3", "Block scalar content")]
    [DataRow("value: |\n    \n  text\n", "line 2, column 1", "leading blank line")]
    [DataRow("value: |2\n \ttext\n", "line 2, column 2", "Block scalar content")]
    [DataRow("items:\n  -   |0\n", "line 2, column 8", "Invalid block scalar header")]
    [DataRow("items: [one, two]\n", "line 1, column 8", "Flow collections")]
    [DataRow("items: {a: b}\n", "line 1, column 8", "Flow collections")]
    [DataRow("value: 1e9999\n", "line 1, column 8", "Non-finite numbers")]
    [DataRow("items: []extra\n", "line 1, column 8", "Flow collections")]
    [DataRow("value: !custom value\n", "line 1, column 8", "Tags, anchors, aliases")]
    [DataRow("value: &anchor value\n", "line 1, column 8", "Tags, anchors, aliases")]
    [DataRow("value: *anchor\n", "line 1, column 8", "Tags, anchors, aliases")]
    [DataRow("name: Ada\n  extra: wrong\n", "line 2, column 1", "Unexpected indentation")]
    [DataRow("value: one\nvalue: two\n", "line 2, column 1", "Duplicate mapping key")]
    [DataRow("value: \"unfinished\n", "line 1, column 8", "Unterminated quoted scalar")]
    [DataRow("value: 'one' invalid 'two'\n", "line 1, column 12", "Invalid single-quoted scalar")]
    [DataRow("true: value\n", "line 1, column 1", "Mapping keys must be strings")]
    [DataRow("\tvalue: wrong\n", "line 1, column 1", "Tabs cannot be used")]
    [DataRow("- item\n", "line 1, column 1", "top-level YAML value")]
    [DataRow("# empty\n", "line 1, column 1", "document is empty")]
    public void LoadRejectsInvalidYamlWithSourceLocation(string yaml, string location, string message)
    {
        var error = Assert.ThrowsExactly<FormatException>(() => Load(yaml));

        StringAssert.Contains(error.Message, "YAML data file");
        StringAssert.Contains(error.Message, ".yaml");
        StringAssert.Contains(error.Message, location);
        StringAssert.Contains(error.Message, message);
    }

    /// <summary>
    /// Loads a temporary YAML file and removes it after parsing.
    /// </summary>
    private static Dictionary<string, object?> Load(string yaml)
    {
        var path = Path.Combine(Path.GetTempPath(), $"rtemplates-yaml-{Guid.NewGuid():N}.yaml");
        try
        {
            File.WriteAllText(path, yaml);
            return YamlContextDeserializer.Load(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
