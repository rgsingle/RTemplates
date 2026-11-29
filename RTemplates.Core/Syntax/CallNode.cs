using RTemplates.Core.Lexing;
using System.Collections.Generic;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents a statically named call to a reusable definition.
    /// </summary>
    internal sealed class CallNode : TemplateNode
    {
        /// <summary>
        /// Initializes a definition call with parsed argument mappings.
        /// </summary>
        internal CallNode(
            string definitionName,
            IReadOnlyList<CallArgument> arguments,
            SourceLocation location) : base(location)
        {
            DefinitionName = definitionName;
            Arguments = arguments;
        }

        /// <summary>
        /// Gets the statically resolved definition name.
        /// </summary>
        internal string DefinitionName { get; }

        /// <summary>
        /// Gets the caller expression-to-parameter mappings.
        /// </summary>
        internal IReadOnlyList<CallArgument> Arguments { get; }

        /// <summary>
        /// Enumerates this call for compilation-graph validation.
        /// </summary>
        internal override IEnumerable<CallNode> Calls
        {
            get
            {
                yield return this;
            }
        }
    }
}
