using System;

namespace RTemplates.Core.TemplateParts
{
    internal abstract class StatementPart : TemplatePartBase
    {
        protected StatementPart(string raw) : base(raw)
        {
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
