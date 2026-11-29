using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents a comment that is parsed but omitted during rendering.
    /// </summary>
    internal sealed class CommentNode : TemplateNode
    {
        /// <summary>
        /// Initializes a comment node at its source location.
        /// </summary>
        internal CommentNode(SourceLocation location) : base(location)
        {
        }
    }
}
