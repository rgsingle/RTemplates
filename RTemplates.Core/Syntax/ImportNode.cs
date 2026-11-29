using RTemplates.Core.Lexing;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents a definition-library import with no direct rendered output.
    /// </summary>
    internal sealed class ImportNode : TemplateNode
    {
        /// <summary>
        /// Initializes an import node with its resolved source path.
        /// </summary>
        internal ImportNode(string sourcePath, SourceLocation location) : base(location)
        {
            SourcePath = sourcePath;
        }

        /// <summary>
        /// Gets the absolute imported source path.
        /// </summary>
        internal string SourcePath { get; }
    }
}
