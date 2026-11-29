using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Preserves a literal source segment for rendering without transformation.
    /// </summary>
    internal sealed class TextNode : TemplateNode
    {
        /// <summary>
        /// Initializes a literal text node.
        /// </summary>
        internal TextNode(string text, SourceLocation location) : base(location)
        {
            Text = text;
        }

        /// <summary>
        /// Gets the exact source text represented by this node.
        /// </summary>
        internal string Text { get; }

        /// <summary>
        /// Indicates whether this node contains only whitespace.
        /// </summary>
        internal bool IsWhitespace => string.IsNullOrWhiteSpace(Text);
    }
}
