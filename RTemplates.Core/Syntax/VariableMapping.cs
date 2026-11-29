using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Stores one include-time source-to-target variable mapping.
    /// </summary>
    internal sealed record VariableMapping(string Source, string Target, SourceLocation Location);
}
