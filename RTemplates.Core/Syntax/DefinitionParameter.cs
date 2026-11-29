using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Stores one formal definition parameter and optional default expression.
    /// </summary>
    internal sealed record DefinitionParameter(string Name, SourceExpression? DefaultExpression);
}
