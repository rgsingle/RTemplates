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

            var expression = expressionParser.Parse(typeof(string));

            var result = Expression.Lambda(expression).Compile().DynamicInvoke() as string;

            if (result == null)
                throw new Exception($"Expression '{_raw}' could not be converted to a string.");

            return result;
        }
    }
}
