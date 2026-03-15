using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal class CommentPart : TemplatePartBase
    {
        public CommentPart(string raw) : base(raw)
        {
        }

        internal override string Render(Dictionary<string, object>? context) => string.Empty;
    }
}
