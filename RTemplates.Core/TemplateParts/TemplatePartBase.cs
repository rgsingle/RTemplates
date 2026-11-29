using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Defines the render and dependency contract shared by parsed template fragments.
    /// </summary>
    internal abstract class TemplatePartBase
    {
        protected readonly string _raw;

        /// <summary>
        /// Initializes a parsed fragment with its original template text.
        /// </summary>
        protected TemplatePartBase(string raw)
        {
            _raw = raw;
        }

        /// <summary>
        /// Gets source files that this fragment depends on during rendering.
        /// </summary>
        internal virtual IEnumerable<string> IncludedFiles => new string[0];

        /// <summary>
        /// Gets definition calls contained by this fragment for compile-time validation.
        /// </summary>
        internal virtual IEnumerable<CallStatementPart> DefinitionCalls => new CallStatementPart[0];

        /// <summary>
        /// Renders the fragment using the supplied scoped template context.
        /// </summary>
        internal abstract string Render(IReadOnlyDictionary<string, object?>? context);
    }
}
