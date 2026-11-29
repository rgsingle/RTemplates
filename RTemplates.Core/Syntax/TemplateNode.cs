using RTemplates.Core.Lexing;
using System;
using System.Collections.Generic;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Defines the source-aware data contract shared by all typed template syntax nodes.
    /// </summary>
    internal abstract class TemplateNode
    {
        /// <summary>
        /// Initializes a syntax node with its originating source location.
        /// </summary>
        protected TemplateNode(SourceLocation location)
        {
            Location = location;
        }

        /// <summary>
        /// Gets the node's source position and identity.
        /// </summary>
        internal SourceLocation Location { get; }

        /// <summary>
        /// Enumerates definition calls contained by this node and its descendants.
        /// </summary>
        internal virtual IEnumerable<CallNode> Calls => Array.Empty<CallNode>();
    }
}
