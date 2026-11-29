using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Stores one CALL expression and the parameter it supplies.
    /// </summary>
    internal sealed record CallArgument(SourceExpression SourceExpression, string Target);
}
