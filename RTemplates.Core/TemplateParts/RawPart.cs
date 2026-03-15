using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal class RawPart : TemplatePartBase
    {
        public RawPart(string raw) : base(raw)
        {
        }

        internal override string Render(Dictionary<string, object>? context) => _raw;
    }
}
