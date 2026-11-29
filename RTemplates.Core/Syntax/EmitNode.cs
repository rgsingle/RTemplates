using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Specifies the output context for an explicit emit statement.
    /// </summary>
    internal enum EmitEncoding
    {
        None,
        Html,
        Markdown
    }

    /// <summary>
    /// Represents an explicitly formatted or encoded output expression.
    /// </summary>
    internal sealed class EmitNode : TemplateNode
    {
        /// <summary>
        /// Initializes the output operation and its expression.
        /// </summary>
        internal EmitNode(SourceExpression expression, EmitEncoding encoding, string? format, SourceLocation location)
            : base(location)
        {
            Expression = expression;
            Encoding = encoding;
            Format = format;
        }

        internal SourceExpression Expression { get; }
        internal EmitEncoding Encoding { get; }
        internal string? Format { get; }
    }
}
