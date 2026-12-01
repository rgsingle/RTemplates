using System.Globalization;
using System.Text;
using System.Text.Json;

/// <summary>
/// Deserializes the supported block-style YAML subset into template expression contexts.
/// </summary>
internal static class YamlContextDeserializer
{
    /// <summary>
    /// Reads a YAML data or manifest file and requires its root value to be a mapping.
    /// </summary>
    public static Dictionary<string, object?> Load(string path, string kind = "data")
    {
        var parser = new Parser(path, File.ReadAllText(path), kind);
        return parser.Parse();
    }

    /// <summary>
    /// Parses indentation-based mappings, sequences, and common scalar values.
    /// </summary>
    private sealed class Parser
    {
        private readonly string _path;
        private readonly string _kind;
        private readonly List<SourceLine> _lines;
        private readonly string[] _rawLines;
        private int _index;

        /// <summary>
        /// Prepares meaningful source lines while retaining original line numbers.
        /// </summary>
        public Parser(string path, string content, string kind)
        {
            _path = path;
            _kind = kind;
            _rawLines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
            _lines = ReadLines();
        }

        /// <summary>
        /// Parses one complete YAML document and enforces a mapping root.
        /// </summary>
        public Dictionary<string, object?> Parse()
        {
            if (_lines.Count == 0)
                throw Error("The document is empty.", 1, 1);

            var value = ParseBlock(_lines[0].Indent);
            if (_index != _lines.Count)
                throw Error("Unexpected indentation or content.", _lines[_index], _lines[_index].Indent + 1);
            if (value is not Dictionary<string, object?> mapping)
                throw Error("The top-level YAML value must be a mapping/object.", _lines[0], 1);

            return mapping;
        }

        /// <summary>
        /// Parses a mapping or sequence beginning at the requested indentation.
        /// </summary>
        private object? ParseBlock(int indent)
        {
            if (_index >= _lines.Count || _lines[_index].Indent != indent)
                throw Error("Expected an indented mapping or sequence.", _lines[Math.Min(_index, _lines.Count - 1)], indent + 1);

            var line = _lines[_index];
            ValidateIndent(line);
            if (line.Content == "{}" || line.Content == "[]")
            {
                _index++;
                return ParseScalar(line.Content, line, indent + 1);
            }
            if (line.Content.StartsWith("[", StringComparison.Ordinal) ||
                line.Content.StartsWith("{", StringComparison.Ordinal))
                throw Error("Flow collections are not supported.", line, indent + 1);

            return IsSequenceLine(line.Content)
                ? ParseSequence(indent)
                : ParseMapping(indent);
        }

        /// <summary>
        /// Parses mapping entries at one indentation level.
        /// </summary>
        private Dictionary<string, object?> ParseMapping(
            int indent,
            MappingEntry? initialEntry = null)
        {
            var mapping = new Dictionary<string, object?>(StringComparer.Ordinal);
            if (initialEntry.HasValue)
                AddMappingEntry(mapping, initialEntry.Value, indent);

            while (_index < _lines.Count)
            {
                var line = _lines[_index];
                ValidateIndent(line);
                if (line.Indent < indent)
                    break;
                if (line.Indent > indent)
                    throw Error("Unexpected indentation in mapping.", line, indent + 1);
                if (IsSequenceLine(line.Content))
                    throw Error("A mapping cannot contain a sequence entry at the same indentation.", line, indent + 1);

                _index++;
                var entry = ParseMappingEntry(line, line.Content);
                AddMappingEntry(mapping, entry, indent);
            }

            return mapping;
        }

        /// <summary>
        /// Parses sequence entries and mapping items nested in a sequence.
        /// </summary>
        private object?[] ParseSequence(int indent)
        {
            var sequence = new List<object?>();
            while (_index < _lines.Count)
            {
                var line = _lines[_index];
                ValidateIndent(line);
                if (line.Indent < indent)
                    break;
                if (line.Indent > indent)
                    throw Error("Unexpected indentation in sequence.", line, indent + 1);
                if (!IsSequenceLine(line.Content))
                    break;

                _index++;
                var item = line.Content.Length == 1
                    ? string.Empty
                    : line.Content.Substring(1).TrimStart();
                if (item.Length == 0)
                {
                    sequence.Add(ParseNestedValue(indent));
                    continue;
                }

                if (TryParseMappingEntry(line, item, out var firstEntry))
                {
                    sequence.Add(ParseMapping(indent + 2, firstEntry));
                    continue;
                }

                sequence.Add(ParseValue(item, line, line.Indent + line.Content.IndexOf(item, StringComparison.Ordinal) + 1, indent));
            }

            return sequence.ToArray();
        }

        /// <summary>
        /// Parses an entry value or its more-indented child block.
        /// </summary>
        private void AddMappingEntry(
            IDictionary<string, object?> mapping,
            MappingEntry entry,
            int indent)
        {
            if (mapping.ContainsKey(entry.Key))
                throw Error($"Duplicate mapping key '{entry.Key}'.", entry.Line, entry.Column);

            var value = entry.RawValue.Length == 0
                ? ParseNestedValue(indent)
                : ParseValue(entry.RawValue, entry.Line, entry.ValueColumn, indent);
            mapping.Add(entry.Key, value);
        }

        /// <summary>
        /// Parses the next more-indented block or supplies null for an empty value.
        /// </summary>
        private object? ParseNestedValue(int parentIndent)
        {
            if (_index < _lines.Count && _lines[_index].Indent > parentIndent)
                return ParseBlock(_lines[_index].Indent);

            return null;
        }

        /// <summary>
        /// Extracts a plain or quoted mapping key and its associated scalar text.
        /// </summary>
        private MappingEntry ParseMappingEntry(SourceLine line, string text)
        {
            if (!TryParseMappingEntry(line, text, out var entry))
                throw Error("Expected a mapping entry in the form 'key: value'.", line, line.Indent + 1);

            return entry;
        }

        /// <summary>
        /// Attempts to split a mapping entry at its first unquoted colon.
        /// </summary>
        private bool TryParseMappingEntry(SourceLine line, string text, out MappingEntry entry)
        {
            var separator = FindMappingSeparator(text);
            if (separator < 0)
            {
                entry = default;
                return false;
            }

            var textOffset = line.Content.IndexOf(text, StringComparison.Ordinal);
            var keyColumn = line.Indent + textOffset + 1;
            var rawKey = text.Substring(0, separator).Trim();
            if (rawKey.Length == 0)
                throw Error("Mapping keys cannot be empty.", line, keyColumn);

            var key = ParseScalar(rawKey, line, keyColumn);
            if (key is not string stringKey)
                throw Error("Mapping keys must be strings.", line, keyColumn);

            var afterColon = separator + 1;
            if (afterColon < text.Length && !char.IsWhiteSpace(text[afterColon]))
                throw Error("A mapping colon must be followed by whitespace.", line, keyColumn + separator + 1);

            var rawValue = text.Substring(afterColon).Trim();
            while (afterColon < text.Length && char.IsWhiteSpace(text[afterColon]))
                afterColon++;
            var valueColumn = keyColumn + afterColon;
            entry = new MappingEntry(stringKey, rawValue, line, keyColumn, valueColumn);
            return true;
        }

        /// <summary>
        /// Finds the first unquoted colon that separates a mapping key from its value.
        /// </summary>
        private static int FindMappingSeparator(string text)
        {
            var quote = '\0';
            var escaped = false;
            for (var index = 0; index < text.Length; index++)
            {
                var character = text[index];
                if (quote == '"')
                {
                    if (escaped)
                        escaped = false;
                    else if (character == '\\')
                        escaped = true;
                    else if (character == '"')
                        quote = '\0';
                    continue;
                }

                if (quote == '\'')
                {
                    if (character == '\'' && index + 1 < text.Length && text[index + 1] == '\'')
                    {
                        index++;
                        continue;
                    }
                    if (character == '\'')
                        quote = '\0';
                    continue;
                }

                if (character == '"' || character == '\'')
                    quote = character;
                else if (character == ':' &&
                    (index + 1 == text.Length || char.IsWhiteSpace(text[index + 1])))
                    return index;
            }

            return -1;
        }

        /// <summary>
        /// Parses an inline value or a block scalar at the current source position.
        /// </summary>
        private object? ParseValue(string text, SourceLine line, int column, int parentIndent)
        {
            return text[0] is '|' or '>'
                ? ParseBlockScalar(text, line, column, parentIndent)
                : ParseScalar(text, line, column);
        }

        /// <summary>
        /// Reads literal or folded scalar content, including indentation and chomping indicators.
        /// </summary>
        private string ParseBlockScalar(string header, SourceLine line, int column, int parentIndent)
        {
            var folded = header[0] == '>';
            var chomp = '\0';
            var explicitIndent = 0;
            for (var i = 1; i < header.Length; i++)
            {
                var c = header[i];
                if ((c == '+' || c == '-') && chomp == '\0')
                    chomp = c;
                else if (c >= '1' && c <= '9' && explicitIndent == 0)
                    explicitIndent = c - '0';
                else
                    throw Error("Invalid block scalar header.", line, column + i);
            }

            var start = line.Number;
            var end = start;
            var contentIndent = explicitIndent == 0 ? 0 : parentIndent + explicitIndent;
            var leadingBlankIndent = 0;
            var leadingBlankLine = 0;
            while (end < _rawLines.Length - 1 || (end < _rawLines.Length && _rawLines[end].Length > 0))
            {
                var raw = _rawLines[end];
                var indent = CountIndent(raw);
                var blank = indent == raw.Length;
                if (!blank && indent <= parentIndent)
                    break;
                if (!blank && contentIndent == 0)
                {
                    contentIndent = indent;
                    if (leadingBlankIndent > contentIndent)
                        throw Error("A leading blank line is more indented than the block scalar content.", leadingBlankLine, 1);
                }
                if (!blank && indent < contentIndent)
                    throw Error("Block scalar content is less indented than its first line or indentation indicator.", end + 1, indent + 1);
                if (blank && contentIndent == 0)
                {
                    if (indent > leadingBlankIndent)
                    {
                        leadingBlankIndent = indent;
                        leadingBlankLine = end + 1;
                    }
                }
                end++;
            }

            if (contentIndent == 0)
                contentIndent = Math.Max(parentIndent + 1, leadingBlankIndent);
            var lines = new List<BlockScalarLine>();
            for (var i = start; i < end; i++)
            {
                var raw = _rawLines[i];
                var indent = CountIndent(raw);
                if (indent < contentIndent && indent < raw.Length && raw[indent] == '\t')
                    throw Error("Tabs cannot be used for indentation.", i + 1, indent + 1);
                var value = raw.Substring(Math.Min(contentIndent, raw.Length));
                lines.Add(new BlockScalarLine(value, value.Length > 0 && (value[0] == ' ' || value[0] == '\t'), i < _rawLines.Length - 1));
            }
            while (_index < _lines.Count && _lines[_index].Number <= end)
                _index++;

            var result = new StringBuilder();
            for (var i = 0; i < lines.Count; i++)
            {
                var current = lines[i];
                result.Append(current.Text);
                if (!current.HasBreak)
                    continue;
                if (folded && i + 1 < lines.Count && current.Text.Length > 0 && !current.MoreIndented)
                {
                    var next = lines[i + 1];
                    if (next.Text.Length > 0 && !next.MoreIndented)
                    {
                        result.Append(' ');
                        continue;
                    }
                    if (next.Text.Length == 0)
                    {
                        var nextContent = i + 2;
                        while (nextContent < lines.Count && lines[nextContent].Text.Length == 0)
                            nextContent++;
                        if (nextContent < lines.Count && !lines[nextContent].MoreIndented)
                            continue;
                    }
                }
                result.Append('\n');
            }

            if (chomp != '+')
            {
                var length = result.Length;
                while (result.Length > 0 && result[result.Length - 1] == '\n')
                    result.Length--;
                if (chomp != '-' && result.Length > 0 && result.Length < length)
                    result.Append('\n');
            }
            return result.ToString();
        }

        /// <summary>
        /// Converts one scalar to a CLR value or reports unsupported YAML syntax.
        /// </summary>
        private object? ParseScalar(string text, SourceLine line, int column)
        {
            text = text.Trim();
            if (text.Length == 0)
                return string.Empty;

            if (text[0] == '"' || text[0] == '\'')
                return ParseQuotedScalar(text, line, column);
            if (text == "[]")
                return Array.Empty<object?>();
            if (text == "{}")
                return new Dictionary<string, object?>(StringComparer.Ordinal);
            if (text[0] is '[' or '{')
                throw Error("Flow collections are not supported.", line, column);
            if (text[0] is '!' or '&' or '*' or '|' or '>')
                throw Error("Tags, anchors, aliases, and block scalar keys are not supported.", line, column);

            if (text == "~" ||
                string.Equals(text, "null", StringComparison.OrdinalIgnoreCase))
                return null;
            if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase))
                return false;
            if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
                return integer;
            if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var longInteger))
                return longInteger;
            if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalNumber))
                return decimalNumber;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var doubleNumber))
            {
                if (double.IsNaN(doubleNumber) || double.IsInfinity(doubleNumber))
                    throw Error("Non-finite numbers are not supported.", line, column);
                return doubleNumber;
            }

            return text;
        }

        /// <summary>
        /// Parses quoted strings using YAML single-quote doubling and JSON-compatible double quotes.
        /// </summary>
        private object ParseQuotedScalar(string text, SourceLine line, int column)
        {
            var quote = text[0];
            if (text.Length < 2 || text[text.Length - 1] != quote)
                throw Error("Unterminated quoted scalar.", line, column);

            var inner = text.Substring(1, text.Length - 2);
            if (quote == '\'')
            {
                for (var index = 0; index < inner.Length; index++)
                {
                    if (inner[index] != '\'')
                        continue;
                    if (index + 1 >= inner.Length || inner[index + 1] != '\'')
                        throw Error("Invalid single-quoted scalar.", line, column + index + 1);
                    index++;
                }
                return inner.Replace("''", "'", StringComparison.Ordinal);
            }

            try
            {
                return JsonSerializer.Deserialize<string>(text)
                    ?? throw Error("A quoted string cannot be null.", line, column);
            }
            catch (JsonException exception)
            {
                throw Error($"Invalid double-quoted scalar: {exception.Message}", line, column);
            }
        }

        /// <summary>
        /// Indexes non-empty, uncommented lines while preserving the original raw lines.
        /// </summary>
        private List<SourceLine> ReadLines()
        {
            var lines = new List<SourceLine>();
            for (var index = 0; index < _rawLines.Length; index++)
            {
                var raw = _rawLines[index].TrimEnd(' ');
                var indent = CountIndent(raw);

                var uncommented = StripComment(raw.Substring(indent)).TrimEnd();
                if (uncommented.Length == 0 && (indent == raw.Length || raw[indent] != '\t'))
                    continue;
                lines.Add(new SourceLine(index + 1, indent, uncommented));
            }

            return lines;
        }

        /// <summary>
        /// Counts leading spaces without treating tabs as indentation.
        /// </summary>
        private static int CountIndent(string raw)
        {
            var indent = 0;
            while (indent < raw.Length && raw[indent] == ' ')
                indent++;
            return indent;
        }

        /// <summary>
        /// Rejects tab indentation outside block scalar content.
        /// </summary>
        private void ValidateIndent(SourceLine line)
        {
            if (_rawLines[line.Number - 1].Length > line.Indent &&
                _rawLines[line.Number - 1][line.Indent] == '\t')
                throw Error("Tabs cannot be used for indentation.", line, line.Indent + 1);
        }

        /// <summary>
        /// Removes a comment outside quoted scalars.
        /// </summary>
        private static string StripComment(string text)
        {
            var quote = '\0';
            var escaped = false;
            for (var index = 0; index < text.Length; index++)
            {
                var character = text[index];
                if (quote == '"')
                {
                    if (escaped)
                        escaped = false;
                    else if (character == '\\')
                        escaped = true;
                    else if (character == '"')
                        quote = '\0';
                    continue;
                }

                if (quote == '\'')
                {
                    if (character == '\'' && index + 1 < text.Length && text[index + 1] == '\'')
                    {
                        index++;
                        continue;
                    }
                    if (character == '\'')
                        quote = '\0';
                    continue;
                }

                if (character == '"' || character == '\'')
                    quote = character;
                else if (character == '#' &&
                    (index == 0 || char.IsWhiteSpace(text[index - 1])))
                    return text.Substring(0, index).TrimEnd();
            }

            return text;
        }

        /// <summary>
        /// Identifies a sequence marker at the beginning of a block line.
        /// </summary>
        private static bool IsSequenceLine(string text) =>
            text == "-" || (text.StartsWith("- ", StringComparison.Ordinal));

        /// <summary>
        /// Creates a source-located YAML syntax error.
        /// </summary>
        private FormatException Error(string message, SourceLine line, int column) =>
            Error(message, line.Number, column);

        /// <summary>
        /// Creates a source-located YAML syntax error.
        /// </summary>
        private FormatException Error(string message, int line, int column) =>
            new($"YAML {_kind} file '{_path}' at line {line}, column {column}: {message}");
    }

    /// <summary>
    /// Stores source text and its original indentation and line number.
    /// </summary>
    private readonly record struct SourceLine(int Number, int Indent, string Content);

    /// <summary>
    /// Stores normalized block scalar content and its original line break.
    /// </summary>
    private readonly record struct BlockScalarLine(string Text, bool MoreIndented, bool HasBreak);

    /// <summary>
    /// Stores the parsed components of one mapping entry.
    /// </summary>
    private readonly record struct MappingEntry(
        string Key,
        string RawValue,
        SourceLine Line,
        int Column,
        int ValueColumn);
}
