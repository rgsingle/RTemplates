using RTemplates.Core.Lexing;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents a conditional statement and its ordered branches.
    /// </summary>
    internal sealed class IfNode : TemplateNode
    {
        /// <summary>
        /// Initializes an IF statement with optional alternate and fallback branches.
        /// </summary>
        internal IfNode(
            ConditionalBranch firstBranch,
            IReadOnlyList<ConditionalBranch> elseIfBranches,
            TemplateDocument? elseBody,
            SourceLocation location) : base(location)
        {
            FirstBranch = firstBranch;
            ElseIfBranches = elseIfBranches;
            ElseBody = elseBody;
        }

        /// <summary>
        /// Gets the primary condition and body.
        /// </summary>
        internal ConditionalBranch FirstBranch { get; }

        /// <summary>
        /// Gets alternate branches in declaration order.
        /// </summary>
        internal IReadOnlyList<ConditionalBranch> ElseIfBranches { get; }

        /// <summary>
        /// Gets the optional final branch.
        /// </summary>
        internal TemplateDocument? ElseBody { get; }

        /// <summary>
        /// Enumerates calls from every reachable conditional branch.
        /// </summary>
        internal override IEnumerable<CallNode> Calls =>
            FirstBranch.Body.Calls
                .Concat(ElseIfBranches.SelectMany(branch => branch.Body.Calls))
                .Concat(ElseBody?.Calls ?? Array.Empty<CallNode>());
    }
}
