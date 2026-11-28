using System;
using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal abstract class StatementPart : TemplatePartBase
    {
        protected StatementPart(string raw) : base(raw)
        {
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
