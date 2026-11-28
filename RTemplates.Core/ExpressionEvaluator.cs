using System;
using System.Linq.Expressions;

namespace RTemplates.Core
{
    internal static class ExpressionEvaluator
    {
        internal static object? Evaluate(Expression expression)
        {
            if (expression.Type == typeof(void))
            {
                Expression.Lambda<Action>(expression).Compile()();
                return null;
            }

            var boxedExpression = Expression.Convert(expression, typeof(object));
            return Expression.Lambda<Func<object?>>(boxedExpression).Compile()();
        }
    }
}
