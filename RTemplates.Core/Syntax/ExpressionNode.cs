using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents an expression whose result is inserted into rendered output.
    /// </summary>
    internal sealed class ExpressionNode : TemplateNode
    {
        /// <summary>
        /// Initializes an expression node with its original expression text.
        /// </summary>
        internal ExpressionNode(SourceExpression expression, SourceLocation location) : base(location)
        {
            Expression = expression;
        }

        /// <summary>
        /// Gets the expression text passed to the expression evaluator.
        /// </summary>
        internal SourceExpression Expression { get; }
    }
}
