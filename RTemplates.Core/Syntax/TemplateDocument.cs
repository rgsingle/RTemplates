using System.Collections.Generic;
using System.Linq;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents one fully parsed template source and owns its typed syntax tree.
    /// </summary>
    internal sealed class TemplateDocument
    {
        /// <summary>
        /// Initializes a parsed document with its top-level syntax nodes.
        /// </summary>
        internal TemplateDocument(IReadOnlyList<TemplateNode> nodes)
        {
            Nodes = nodes;
        }

        /// <summary>
        /// Gets the document's top-level syntax nodes in source order.
        /// </summary>
        internal IReadOnlyList<TemplateNode> Nodes { get; }

        /// <summary>
        /// Indicates whether the document contains only reusable definition-library syntax.
        /// </summary>
        internal bool IsDefinitionLibrary =>
            Nodes.All(node => node is DefinitionNode or ImportNode or CommentNode ||
                node is TextNode text && text.IsWhitespace);

        /// <summary>
        /// Enumerates every definition call reachable from this document.
        /// </summary>
        internal IEnumerable<CallNode> Calls =>
            Nodes.SelectMany(node => node.Calls);
    }
}
