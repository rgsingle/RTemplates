using RTemplates.Core.Lexing;
using System.Collections.Generic;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents an integer-indexed repetition statement.
    /// </summary>
    internal sealed class ForNode : TemplateNode
    {
        /// <summary>
        /// Initializes a FOR statement with its iteration variable, bound, and parsed body.
        /// </summary>
        internal ForNode(
            string variable,
            SourceExpression upperBound,
            TemplateDocument body,
            SourceLocation location) : base(location)
        {
            Variable = variable;
            UpperBound = upperBound;
            Body = body;
        }

        /// <summary>
        /// Gets the zero-based iteration variable name.
        /// </summary>
        internal string Variable { get; }

        /// <summary>
        /// Gets the integer upper-bound expression.
        /// </summary>
        internal SourceExpression UpperBound { get; }

        /// <summary>
        /// Gets the repeated body.
        /// </summary>
        internal TemplateDocument Body { get; }

        /// <summary>
        /// Enumerates calls nested in the repeated body.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Body.Calls;
    }
}
