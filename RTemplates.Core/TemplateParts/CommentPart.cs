using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal class CommentPart : TemplatePartBase
    {
        public CommentPart(string raw) : base(raw)
        {
        }

        internal override string Render(IReadOnlyDictionary<string, object?>? context) => string.Empty;
    }
}
