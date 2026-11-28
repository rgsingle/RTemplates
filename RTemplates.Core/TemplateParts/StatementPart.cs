using System;
using System.Collections.Generic;
using System.Linq;

namespace RTemplates.Core.TemplateParts
{
    internal abstract class StatementPart : TemplatePartBase
    {
        protected readonly record struct ScannedStatement(int Start, int End, string Text);

        protected StatementPart(string raw) : base(raw)
        {
        }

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

        internal static StatementPart ParseBlock(
            string templateText,
            string statement,
            string? baseDirectory,
            int bodyStart,
            out int endPosition)
        {
            if (IsStatement(statement, "IF", out var condition))
            {
                if (string.IsNullOrWhiteSpace(condition))
                    throw new TemplateParseException("IF statement requires a condition", bodyStart);

                return IfStatementPart.Parse(templateText, condition, baseDirectory, bodyStart, out endPosition);
            }

            if (IsStatement(statement, "FOR", out var forArguments))
                return ForStatementPart.Parse(templateText, forArguments, baseDirectory, bodyStart, out endPosition);

            if (IsStatement(statement, "FOREACH", out var foreachArguments))
                return ForEachStatementPart.Parse(templateText, foreachArguments, baseDirectory, bodyStart, out endPosition);

            if (IsStatement(statement, "INCLUDE", out var includeArguments))
                return IncludeStatementPart.Parse(includeArguments, baseDirectory, bodyStart, out endPosition);

            throw new TemplateParseException($"Unknown statement '{statement}'", bodyStart);
        }

        protected static bool IsBlockStart(string statement)
        {
            return IsStatement(statement, "IF", out _) ||
                IsStatement(statement, "FOR", out _) ||
                IsStatement(statement, "FOREACH", out _);
        }

        protected static string ExpectedBlockEnd(string statement)
        {
            if (IsStatement(statement, "IF", out _))
                return "ENDIF";
            if (IsStatement(statement, "FOR", out _))
                return "ENDFOR";
            if (IsStatement(statement, "FOREACH", out _))
                return "ENDFOREACH";

            throw new ArgumentException($"'{statement}' is not a block start statement.", nameof(statement));
        }

        protected static void EnsureMatchingBlockEnd(Stack<string> expectedEnds, string statement, int position)
        {
            var actualEnd = new[] { "ENDIF", "ENDFOR", "ENDFOREACH" }
                .FirstOrDefault(name => IsStatement(statement, name, out _));
            if (actualEnd == null)
                throw new ArgumentException($"'{statement}' is not a block end statement.", nameof(statement));

            if (expectedEnds.Peek() != actualEnd)
                throw new TemplateParseException($"Expected '{expectedEnds.Peek()}' but found '{statement}'", position);

            expectedEnds.Pop();
        }

        protected static bool IsBlockEnd(string statement, out string argument)
        {
            return IsStatement(statement, "ENDIF", out argument) ||
                IsStatement(statement, "ENDFOR", out argument) ||
                IsStatement(statement, "ENDFOREACH", out argument);
        }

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
