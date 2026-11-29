using RTemplates.Core.Lexing;
using System.Collections.Generic;

namespace RTemplates.Core.Syntax
{
    /// <summary>
    /// Represents a named reusable template definition and its isolated parameter interface.
    /// </summary>
    internal sealed class DefinitionNode : TemplateNode
    {
        /// <summary>
        /// Initializes a named definition with ordered parameters and a parsed body.
        /// </summary>
        internal DefinitionNode(
            string name,
            IReadOnlyList<DefinitionParameter> parameters,
            TemplateDocument body,
            SourceLocation location) : base(location)
        {
            Name = name;
            Parameters = parameters;
            Body = body;
        }

        /// <summary>
        /// Gets the name used to invoke this definition.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Gets the ordered formal parameter declarations.
        /// </summary>
        internal IReadOnlyList<DefinitionParameter> Parameters { get; }

        /// <summary>
        /// Gets the definition's parsed output body.
        /// </summary>
        internal TemplateDocument Body { get; }

        /// <summary>
        /// Enumerates calls nested in the definition body.
        /// </summary>
        internal override IEnumerable<CallNode> Calls => Body.Calls;
    }
}
