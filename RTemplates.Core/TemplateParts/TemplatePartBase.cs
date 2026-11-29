using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal abstract class TemplatePartBase
    {
        protected readonly string _raw;

        protected TemplatePartBase(string raw)
        {
            _raw = raw;
        }

        internal virtual IEnumerable<string> IncludedFiles => new string[0];

        internal abstract string Render(IReadOnlyDictionary<string, object?>? context);
    }
}
