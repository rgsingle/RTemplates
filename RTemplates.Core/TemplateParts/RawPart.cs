using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Preserves literal template text without interpretation.
    /// </summary>
    internal class RawPart : TemplatePartBase
    {
        /// <summary>
        /// Initializes a literal fragment.
        /// </summary>
        public RawPart(string raw) : base(raw)
        {
        }

        /// <summary>
        /// Indicates whether the fragment contains no renderable content for definition-library validation.
        /// </summary>
        internal bool IsWhitespace => string.IsNullOrWhiteSpace(_raw);

        /// <summary>
        /// Returns the literal text unchanged.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context) => _raw;
    }
}
