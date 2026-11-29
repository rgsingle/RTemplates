using System;
using System.Collections.Generic;
using System.Linq;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Provides shared parsing, nesting, and argument utilities for statement-based template parts.
    /// </summary>
    internal abstract class StatementPart : TemplatePartBase
    {
        /// <summary>
        /// Describes a statement encountered while scanning a nested block.
        /// </summary>
        protected readonly record struct ScannedStatement(int Start, int End, string Text);

        /// <summary>
        /// Initializes a statement fragment with its normalized source text.
        /// </summary>
        protected StatementPart(string raw) : base(raw)
        {
        }

        /// <summary>
        /// Finds the next statement delimiter and reports its range and trimmed contents.
        /// </summary>
        protected static ScannedStatement ScanNextStatement(
            string templateText,
            int segmentStart,
            int bodyStart,
            string missingStatementMessage)
        {
            var statementStart = templateText.IndexOf("{%", segmentStart, StringComparison.Ordinal);
            if (statementStart < 0)
                throw new TemplateParseException(missingStatementMessage, bodyStart);

            var statementEnd = templateText.IndexOf("%}", statementStart + 2, StringComparison.Ordinal);
            if (statementEnd < 0)
                throw new TemplateParseException("'%}' expected", statementStart);

            var statement = templateText.Substring(statementStart + 2, statementEnd - statementStart - 2).Trim();
            return new ScannedStatement(statementStart, statementEnd, statement);
        }

        /// <summary>
        /// Dispatches a parsed statement to its control-flow, include, definition, or call handler.
        /// </summary>
        internal static StatementPart ParseBlock(
            string templateText,
            string statement,
            string? baseDirectory,
            TemplateCompilation compilation,
            int bodyStart,
            out int endPosition)
        {
            if (IsStatement(statement, "IF", out var condition))
            {
                if (string.IsNullOrWhiteSpace(condition))
                    throw new TemplateParseException("IF statement requires a condition", bodyStart);

                return IfStatementPart.Parse(templateText, condition, baseDirectory, compilation, bodyStart, out endPosition);
            }

            if (IsStatement(statement, "FOR", out var forArguments))
                return ForStatementPart.Parse(templateText, forArguments, baseDirectory, compilation, bodyStart, out endPosition);

            if (IsStatement(statement, "FOREACH", out var foreachArguments))
                return ForEachStatementPart.Parse(templateText, foreachArguments, baseDirectory, compilation, bodyStart, out endPosition);

            if (IsStatement(statement, "INCLUDE", out var includeArguments))
                return IncludeStatementPart.Parse(includeArguments, baseDirectory, compilation, bodyStart, out endPosition);

            if (IsStatement(statement, "IMPORT", out var importArguments))
                return ImportStatementPart.Parse(importArguments, baseDirectory, compilation, bodyStart, out endPosition);

            if (IsStatement(statement, "DEFINE", out var defineArguments))
                return DefinitionStatementPart.Parse(
                    templateText,
                    defineArguments,
                    baseDirectory,
                    compilation,
                    bodyStart,
                    out endPosition);

            if (IsStatement(statement, "CALL", out var callArguments))
                return CallStatementPart.Parse(callArguments, compilation, bodyStart, out endPosition);

            throw new TemplateParseException($"Unknown statement '{statement}'", bodyStart);
        }

        /// <summary>
        /// Determines whether a statement opens a nested block that requires a matching end.
        /// </summary>
        protected static bool IsBlockStart(string statement)
        {
            return IsStatement(statement, "IF", out _) ||
                IsStatement(statement, "FOR", out _) ||
                IsStatement(statement, "FOREACH", out _) ||
                IsStatement(statement, "DEFINE", out _);
        }

        /// <summary>
        /// Returns the matching end keyword for a supported block start.
        /// </summary>
        protected static string ExpectedBlockEnd(string statement)
        {
            if (IsStatement(statement, "IF", out _))
                return "ENDIF";
            if (IsStatement(statement, "FOR", out _))
                return "ENDFOR";
            if (IsStatement(statement, "FOREACH", out _))
                return "ENDFOREACH";
            if (IsStatement(statement, "DEFINE", out _))
                return "ENDDEFINE";

            throw new ArgumentException($"'{statement}' is not a block start statement.", nameof(statement));
        }

        /// <summary>
        /// Validates and consumes a nested block end against the parser's expected stack.
        /// </summary>
        protected static void EnsureMatchingBlockEnd(Stack<string> expectedEnds, string statement, int position)
        {
            var actualEnd = new[] { "ENDIF", "ENDFOR", "ENDFOREACH", "ENDDEFINE" }
                .FirstOrDefault(name => IsStatement(statement, name, out _));
            if (actualEnd == null)
                throw new ArgumentException($"'{statement}' is not a block end statement.", nameof(statement));

            if (expectedEnds.Peek() != actualEnd)
                throw new TemplateParseException($"Expected '{expectedEnds.Peek()}' but found '{statement}'", position);

            expectedEnds.Pop();
        }

        /// <summary>
        /// Determines whether a statement is one of the supported block end keywords.
        /// </summary>
        protected static bool IsBlockEnd(string statement, out string argument)
        {
            return IsStatement(statement, "ENDIF", out argument) ||
                IsStatement(statement, "ENDFOR", out argument) ||
                IsStatement(statement, "ENDFOREACH", out argument) ||
                IsStatement(statement, "ENDDEFINE", out argument);
        }

        /// <summary>
        /// Determines whether a statement is a single fragment that block scanners should preserve.
        /// </summary>
        protected static bool IsNonBlockStatement(string statement)
        {
            return IsStatement(statement, "INCLUDE", out _) ||
                IsStatement(statement, "IMPORT", out _) ||
                IsStatement(statement, "CALL", out _);
        }

        /// <summary>
        /// Extracts an otherwise unqualified double-quoted file path from a statement.
        /// </summary>
        protected static string ParseQuotedPath(string arguments, string statementName, int position)
        {
            var pathEnd = arguments.IndexOf('"', 1);
            if (arguments.Length < 2 || arguments[0] != '"' || pathEnd < 1)
                throw new TemplateParseException($"{statementName} statement requires a quoted template path", position);
            if (!string.IsNullOrWhiteSpace(arguments[(pathEnd + 1)..]))
                throw new TemplateParseException($"{statementName} accepts only a quoted template path", position);

            var path = arguments[1..pathEnd];
            if (string.IsNullOrWhiteSpace(path))
                throw new TemplateParseException($"{statementName} template path cannot be empty", position);

            return path;
        }

        /// <summary>
        /// Splits a statement argument list on top-level commas while respecting expressions and quotes.
        /// </summary>
        protected static IReadOnlyList<string> SplitArguments(string arguments, int position, string statementName)
        {
            var values = new List<string>();
            var start = 0;
            var depth = 0;
            var quote = '\0';
            var escaped = false;
            for (var index = 0; index < arguments.Length; index++)
            {
                var character = arguments[index];
                if (quote != '\0')
                {
                    if (escaped)
                        escaped = false;
                    else if (character == '\\')
                        escaped = true;
                    else if (character == quote)
                        quote = '\0';
                    continue;
                }

                if (character is '"' or '\'')
                {
                    quote = character;
                }
                else if (character is '(' or '[')
                {
                    depth++;
                }
                else if (character is ')' or ']')
                {
                    depth--;
                    if (depth < 0)
                        throw new TemplateParseException($"{statementName} argument list has unmatched brackets", position);
                }
                else if (character == ',' && depth == 0)
                {
                    AddArgument(arguments, start, index, position, statementName, values);
                    start = index + 1;
                }
            }

            if (quote != '\0' || depth != 0)
                throw new TemplateParseException($"{statementName} argument list has an unterminated quote or bracket", position);

            AddArgument(arguments, start, arguments.Length, position, statementName, values);
            return values;
        }

        /// <summary>
        /// Adds a trimmed argument segment and rejects accidental empty list entries.
        /// </summary>
        private static void AddArgument(
            string text,
            int start,
            int end,
            int position,
            string statementName,
            ICollection<string> values)
        {
            var value = text[start..end].Trim();
            if (value.Length == 0)
                throw new TemplateParseException($"{statementName} argument list contains an empty argument", position);
            values.Add(value);
        }

        /// <summary>
        /// Recognizes a case-sensitive statement keyword with a word boundary and extracts its arguments.
        /// </summary>
        internal static bool IsStatement(string statement, string name, out string argument)
        {
            argument = string.Empty;

            if (statement.Length < name.Length)
                return false;

            if (!statement.StartsWith(name, StringComparison.Ordinal))
                return false;

            if (statement.Length > name.Length && !char.IsWhiteSpace(statement[name.Length]))
                return false;

            argument = statement.Length == name.Length
                ? string.Empty
                : statement[name.Length..].Trim();

            return true;
        }
    }
}
