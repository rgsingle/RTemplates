using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Text;

namespace RTemplates.Core
{
    /// <summary>
    /// Holds one immutable view of render variables and creates isolated child scopes.
    /// </summary>
    internal sealed class RenderContext
    {
        private static readonly IReadOnlyDictionary<string, object?> EmptyValues =
            new Dictionary<string, object?>(StringComparer.Ordinal);

        /// <summary>
        /// Initializes a render scope over the caller-provided values without mutating them.
        /// </summary>
        internal RenderContext(IReadOnlyDictionary<string, object?>? values)
        {
            Values = values ?? EmptyValues;
        }

        /// <summary>
        /// Gets the variables visible in this scope.
        /// </summary>
        internal IReadOnlyDictionary<string, object?> Values { get; }

        /// <summary>
        /// Creates a child scope containing the current variables plus replacement loop values.
        /// </summary>
        internal RenderContext WithValues(IReadOnlyDictionary<string, object?> values)
        {
            var child = new Dictionary<string, object?>(Values);
            foreach (var value in values)
                child[value.Key] = value.Value;
            return new RenderContext(child);
        }

        /// <summary>
        /// Attempts to resolve one variable in the current scope.
        /// </summary>
        internal bool TryGetValue(string name, out object? value) =>
            Values.TryGetValue(name, out value);
    }

    /// <summary>
    /// Renders typed template documents independently of parsing and compilation concerns.
    /// </summary>
    internal sealed class TemplateRenderer
    {
        private readonly TemplateCompilation _compilation;
        private readonly HashSet<string> _activeDefinitions = new(StringComparer.Ordinal);

        /// <summary>
        /// Initializes a renderer against the completed definition graph.
        /// </summary>
        internal TemplateRenderer(TemplateCompilation compilation)
        {
            _compilation = compilation;
        }

        /// <summary>
        /// Renders an entry document against a fresh non-mutating render context.
        /// </summary>
        internal string Render(
            TemplateDocument document,
            IReadOnlyDictionary<string, object?>? values)
        {
            return RenderDocument(document, new RenderContext(values));
        }

        /// <summary>
        /// Renders one document's nodes in source order.
        /// </summary>
        private string RenderDocument(TemplateDocument document, RenderContext context)
        {
            var output = new StringBuilder();
            foreach (var node in document.Nodes)
                output.Append(RenderNode(node, context));
            return output.ToString();
        }

        /// <summary>
        /// Dispatches a typed syntax node to its rendering operation.
        /// </summary>
        private string RenderNode(TemplateNode node, RenderContext context)
        {
            return node switch
            {
                TextNode text => text.Text,
                CommentNode => string.Empty,
                ExpressionNode expression => RenderExpression(expression, context),
                IfNode conditional => RenderIf(conditional, context),
                ForNode loop => RenderFor(loop, context),
                ForEachNode loop => RenderForEach(loop, context),
                IncludeNode include => RenderInclude(include, context),
                ImportNode => string.Empty,
                DefinitionNode => string.Empty,
                CallNode call => RenderCall(call, context),
                _ => throw new InvalidOperationException($"Unsupported template node '{node.GetType().Name}'.")
            };
        }

        /// <summary>
        /// Evaluates an output expression and rejects null results like the compatibility engine.
        /// </summary>
        private static string RenderExpression(ExpressionNode node, RenderContext context)
        {
            var parser = new ExpressionParser(node.Expression, context.Values);
            var expression = parser.Parse(null);
            var result = ExpressionEvaluator.Evaluate(expression);
            if (result == null)
                throw new InvalidOperationException($"Expression '{node.Expression}' returned null.");
            return result.ToString()!;
        }

        /// <summary>
        /// Evaluates ordered conditional branches and renders only the first matching body.
        /// </summary>
        private string RenderIf(IfNode node, RenderContext context)
        {
            if (EvaluateCondition(node.FirstBranch.Condition, context))
                return RenderDocument(node.FirstBranch.Body, context);

            foreach (var branch in node.ElseIfBranches)
            {
                if (EvaluateCondition(branch.Condition, context))
                    return RenderDocument(branch.Body, context);
            }

            return node.ElseBody == null
                ? string.Empty
                : RenderDocument(node.ElseBody, context);
        }

        /// <summary>
        /// Requires a conditional expression to evaluate to a Boolean.
        /// </summary>
        private static bool EvaluateCondition(string condition, RenderContext context)
        {
            var parser = new ExpressionParser(condition, context.Values);
            var expression = parser.Parse(typeof(bool));
            return ExpressionEvaluator.Evaluate(expression) is true;
        }

        /// <summary>
        /// Renders an integer-bounded loop with per-iteration child scope values.
        /// </summary>
        private string RenderFor(ForNode node, RenderContext context)
        {
            var parser = new ExpressionParser(node.UpperBound, context.Values);
            var expression = parser.Parse(typeof(int));
            var upperBound = ExpressionEvaluator.Evaluate(expression);
            if (upperBound is not int iterationCount)
                throw new InvalidOperationException($"FOR upper bound '{node.UpperBound}' did not evaluate to an integer.");

            var output = new StringBuilder();
            for (var iteration = 0; iteration < iterationCount; iteration++)
            {
                var iterationContext = context.WithValues(new Dictionary<string, object?>
                {
                    [node.Variable] = iteration
                });
                output.Append(RenderDocument(node.Body, iterationContext));
            }

            return output.ToString();
        }

        /// <summary>
        /// Renders an array once per element with item and index variables.
        /// </summary>
        private string RenderForEach(ForEachNode node, RenderContext context)
        {
            if (!context.TryGetValue(node.Collection, out var collection))
                throw new KeyNotFoundException($"FOREACH collection variable '{node.Collection}' was not provided.");
            if (collection is not Array array)
                throw new InvalidOperationException($"FOREACH variable '{node.Collection}' must contain an array.");

            var output = new StringBuilder();
            var index = 0;
            foreach (var item in array)
            {
                var iterationContext = context.WithValues(new Dictionary<string, object?>
                {
                    [node.Variable] = item,
                    [node.IndexVariable] = index++
                });
                output.Append(RenderDocument(node.Body, iterationContext));
            }

            return output.ToString();
        }

        /// <summary>
        /// Renders an included document with either inherited or explicitly projected variables.
        /// </summary>
        private string RenderInclude(IncludeNode node, RenderContext context)
        {
            if (node.Mappings == null)
                return RenderDocument(node.Document, context);

            var values = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var mapping in node.Mappings)
            {
                if (!context.TryGetValue(mapping.Source, out var value))
                    throw new KeyNotFoundException($"INCLUDE source variable '{mapping.Source}' was not provided.");
                values.Add(mapping.Target, value);
            }

            return RenderDocument(node.Document, new RenderContext(values));
        }

        /// <summary>
        /// Evaluates call arguments, creates an isolated definition scope, and renders its body.
        /// </summary>
        private string RenderCall(CallNode call, RenderContext caller)
        {
            if (!_activeDefinitions.Add(call.DefinitionName))
                throw new InvalidOperationException($"Recursive definition call '{call.DefinitionName}' was not allowed.");

            try
            {
                var definition = _compilation.GetDefinition(
                    call.DefinitionName,
                    call.Location.Offset);
                var callContext = CreateCallContext(definition, call.Arguments, caller);
                return RenderDocument(definition.Body, new RenderContext(callContext));
            }
            finally
            {
                _activeDefinitions.Remove(call.DefinitionName);
            }
        }

        /// <summary>
        /// Evaluates explicit arguments and declaration-ordered defaults into a new isolated dictionary.
        /// </summary>
        private static IReadOnlyDictionary<string, object?> CreateCallContext(
            DefinitionNode definition,
            IReadOnlyList<CallArgument> arguments,
            RenderContext caller)
        {
            var argumentValues = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var argument in arguments)
            {
                var parser = new ExpressionParser(argument.SourceExpression, caller.Values);
                argumentValues[argument.Target] = ExpressionEvaluator.Evaluate(parser.Parse(null));
            }

            var callContext = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var parameter in definition.Parameters)
            {
                if (argumentValues.TryGetValue(parameter.Name, out var value))
                {
                    callContext[parameter.Name] = value;
                }
                else if (parameter.DefaultExpression != null)
                {
                    var parser = new ExpressionParser(parameter.DefaultExpression, callContext);
                    callContext[parameter.Name] = ExpressionEvaluator.Evaluate(parser.Parse(null));
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Definition '{definition.Name}' requires parameter '{parameter.Name}'.");
                }
            }

            return callContext;
        }
    }
}
