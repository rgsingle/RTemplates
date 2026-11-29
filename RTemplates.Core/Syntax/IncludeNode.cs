using RTemplates.Core.Lexing;
using System.Collections.Generic;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents a parsed relative include and its child document.
    /// </summary>
    internal sealed class IncludeNode : TemplateNode
    {
        /// <summary>
        /// Initializes an include with its resolved path, child document, and optional mappings.
        /// </summary>
        internal IncludeNode(
            string sourcePath,
            TemplateDocument document,
            IReadOnlyList<VariableMapping>? mappings,
            SourceLocation location) : base(location)
        {
            SourcePath = sourcePath;
            Document = document;
            Mappings = mappings;
        }

        /// <summary>
        /// Gets the absolute included source path.
        /// </summary>
        internal string SourcePath { get; }

        /// <summary>
        /// Gets the included template's parsed document.
        /// </summary>
        internal TemplateDocument Document { get; }

        /// <summary>
        /// Gets optional selected-variable mappings, or <c>null</c> to inherit all variables.
        /// </summary>
        internal IReadOnlyList<VariableMapping>? Mappings { get; }

        /// <summary>
        /// Enumerates calls from the included document.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Document.Calls;
    }
}
