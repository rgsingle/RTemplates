using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Stores one conditional branch and its parsed body.
    /// </summary>
    internal sealed class ConditionalBranch
    {
        /// <summary>
        /// Initializes one branch of an IF statement.
        /// </summary>
        internal ConditionalBranch(SourceExpression condition, TemplateDocument body)
        {
            Condition = condition;
            Body = body;
        }

        /// <summary>
        /// Gets the expression required to select this branch.
        /// </summary>
        internal SourceExpression Condition { get; }

        /// <summary>
        /// Gets the branch's parsed body.
        /// </summary>
        internal TemplateDocument Body { get; }
    }
}
