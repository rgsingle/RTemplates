using System;
using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal class StatementPart : TemplatePartBase
    {
        public StatementPart(string raw) : base(raw)
        {
        }

        internal override string Render(Dictionary<string, object>? context)
        {
            throw new NotImplementedException();
        }
    }
}
