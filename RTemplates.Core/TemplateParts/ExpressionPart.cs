using RTemplates.Dynamic;
using System;
using System.Collections.Generic;

namespace RTemplates.Core.TemplateParts
{
    internal class ExpressionPart : TemplatePartBase
    {
        public ExpressionPart(string raw) : base(raw)
        {
        }

        internal override string Render(IReadOnlyDictionary<string, object?>? context)
        {
            var expressionParser = new ExpressionParser(_raw, context);

            var expression = expressionParser.Parse(null);
            var result = ExpressionEvaluator.Evaluate(expression);

            if (result == null)
                throw new InvalidOperationException($"Expression '{_raw}' returned null.");

            return result.ToString()!;
        }
    }
}
