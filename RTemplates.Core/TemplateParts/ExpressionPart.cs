using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace RTemplates.Core.TemplateParts
{
    internal class ExpressionPart : TemplatePartBase
    {
        public ExpressionPart(string raw) : base(raw)
        {
        }

        internal override string Render(Dictionary<string, object>? context)
        {
            var expressionParser = new ExpressionParser(_raw, context);

            var expression = expressionParser.Parse(null);

            var result = Expression.Lambda(expression).Compile().DynamicInvoke();

            if (result == null)
                throw new Exception($"Expression '{_raw}' returned null.");

            return result.ToString()!;
        }
    }
}
