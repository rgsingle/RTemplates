using RTemplates.Core.Compilation;
using RTemplates.Core.Lexing;
using RTemplates.Core.Syntax;
using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RTemplates.Core.Rendering
{
    /// <summary>
    /// Renders typed template documents independently of parsing and compilation concerns.
    /// </summary>
    internal sealed class TemplateRenderer
    {
        private readonly TemplateCompilation _compilation;
        private readonly HashSet<string> _activeDefinitions = new(StringComparer.Ordinal);
        private readonly List<TemplateRenderFrame> _frames = new();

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
            return At(node.Location, () => node switch
            {
                TextNode text => text.Text,
                CommentNode => string.Empty,
                ExpressionNode expression => RenderExpression(expression, context),
                EmitNode emit => RenderEmit(emit, context),
                IfNode conditional => RenderIf(conditional, context),
                ForNode loop => RenderFor(loop, context),
                ForEachNode loop => RenderForEach(loop, context),
                IncludeNode include => RenderInclude(include, context),
                ImportNode => string.Empty,
                DefinitionNode => string.Empty,
                CallNode call => RenderCall(call, context),
                _ => throw new InvalidOperationException($"Unsupported template node '{node.GetType().Name}'.")
            });
        }

        /// <summary>
        /// Evaluates an output expression and rejects null results like the compatibility engine.
        /// </summary>
        private string RenderExpression(ExpressionNode node, RenderContext context)
        {
            var expression = ParseExpression(node.Expression, context.Values, null);
            return At(node.Expression.Locate(), () =>
            {
                var result = ExpressionEvaluator.Evaluate(expression);
                if (result == null)
                    throw new InvalidOperationException($"Expression '{node.Expression.Text}' returned null.");
                return result.ToString()!;
            });
        }

        /// <summary>
        /// Evaluates, optionally formats, and encodes an explicit output expression.
        /// </summary>
        private static string RenderEmit(EmitNode node, RenderContext context)
        {
            var parser = new ExpressionParser(node.Expression, context.Values);
            var result = ExpressionEvaluator.Evaluate(parser.Parse(null));
            if (result == null)
                throw new InvalidOperationException($"EMIT expression '{node.Expression}' returned null at {DescribeLocation(node)}.");

            string text;
            if (node.Format == null)
            {
                text = result.ToString()!;
            }
            else
            {
                if (result is not (sbyte or byte or short or ushort or int or uint or long or ulong or
                    float or double or decimal or DateTime or DateTimeOffset or DateOnly or TimeOnly or TimeSpan))
                {
                    throw new InvalidOperationException($"EMIT FORMAT does not support type '{result.GetType().Name}' at {DescribeLocation(node)}.");
                }

                try
                {
                    text = ((IFormattable)result).ToString(node.Format, CultureInfo.InvariantCulture);
                }
                catch (FormatException ex)
                {
                    throw new FormatException($"Invalid EMIT format '{node.Format}' at {DescribeLocation(node)}.", ex);
                }
            }

            return node.Encoding switch
            {
                EmitEncoding.None => text,
                EmitEncoding.Html => EncodeHtml(text),
                EmitEncoding.Markdown => EncodeMarkdown(text, node),
                _ => throw new InvalidOperationException("Unsupported EMIT encoding.")
            };
        }

        /// <summary>
        /// Describes an output statement's source for rendering errors.
        /// </summary>
        private static string DescribeLocation(EmitNode node) =>
            $"{node.Location.SourcePath ?? "<template>"}:{node.Location.Line}:{node.Location.Column}";

        /// <summary>
        /// Encodes the five HTML-sensitive characters without reprocessing output.
        /// </summary>
        private static string EncodeHtml(string text)
        {
            var output = new StringBuilder();
            foreach (var character in text)
            {
                output.Append(character switch
                {
                    '&' => "&amp;",
                    '<' => "&lt;",
                    '>' => "&gt;",
                    '"' => "&quot;",
                    '\'' => "&#39;",
                    _ => character.ToString()
                });
            }
            return output.ToString();
        }

        /// <summary>
        /// Encodes single-line inline Markdown text, rejecting control characters.
        /// </summary>
        private static string EncodeMarkdown(string text, EmitNode node)
        {
            const string punctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";
            var output = new StringBuilder();
            foreach (var character in text)
            {
                if (char.IsControl(character) || character is '\u2028' or '\u2029')
                    throw new InvalidOperationException($"EMIT MARKDOWN does not support control or line separator characters at {DescribeLocation(node)}.");

                switch (character)
                {
                    case '&': output.Append("&amp;"); break;
                    case '<': output.Append("&lt;"); break;
                    case '>': output.Append("&gt;"); break;
                    default:
                        if (punctuation.IndexOf(character) >= 0)
                            output.Append('\\');
                        output.Append(character);
                        break;
                }
            }
            return output.ToString();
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
        private bool EvaluateCondition(SourceExpression condition, RenderContext context)
        {
            var expression = ParseExpression(condition, context.Values, typeof(bool));
            return At(condition.Locate(), () => ExpressionEvaluator.Evaluate(expression) is true);
        }

        /// <summary>
        /// Renders an integer-bounded loop with per-iteration child scope values.
        /// </summary>
        private string RenderFor(ForNode node, RenderContext context)
        {
            var expression = ParseExpression(node.UpperBound, context.Values, typeof(int));
            var iterationCount = At(node.UpperBound.Locate(), () =>
            {
                var upperBound = ExpressionEvaluator.Evaluate(expression);
                if (upperBound is not int count)
                    throw new InvalidOperationException($"FOR upper bound '{node.UpperBound.Text}' did not evaluate to an integer.");
                return count;
            });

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
            object? collection = null;
            var isVariable = node.CollectionIsVariable && context.TryGetValue(node.Collection.Text, out collection);
            if (!isVariable)
            {
                if (node.CollectionIsVariable && node.Collection.Text is not ("true" or "false" or "null"))
                    throw new KeyNotFoundException($"FOREACH collection variable '{node.Collection.Text}' was not provided.");
                collection = EvaluateValue(node.Collection, context.Values);
            }

            if (collection is not Array array)
            {
                var description = isVariable ? "variable" : "expression";
                var message = $"FOREACH {description} '{node.Collection.Text}' must contain an array.";
                if (!isVariable)
                    return At<string>(node.Collection.Locate(), () => throw new InvalidOperationException(message));
                throw new InvalidOperationException(message);
            }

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
            return WithFrame("INCLUDE", node.SourcePath, node.Location, () => RenderIncludedDocument(node, context));
        }

        /// <summary>
        /// Applies include projections before rendering the included body.
        /// </summary>
        private string RenderIncludedDocument(IncludeNode node, RenderContext context)
        {
            if (node.Mappings == null)
                return RenderDocument(node.Document, context);

            var values = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var mapping in node.Mappings)
            {
                At(mapping.Location, () =>
                {
                    if (!context.TryGetValue(mapping.Source, out var value))
                        throw new KeyNotFoundException($"INCLUDE source variable '{mapping.Source}' was not provided.");
                    values.Add(mapping.Target, value);
                    return true;
                });
            }

            return RenderDocument(node.Document, new RenderContext(values));
        }

        /// <summary>
        /// Evaluates call arguments, creates an isolated definition scope, and renders its body.
        /// </summary>
        private string RenderCall(CallNode call, RenderContext caller)
        {
            return WithFrame("CALL", call.DefinitionName, call.Location, () => RenderDefinition(call, caller));
        }

        /// <summary>
        /// Resolves and executes one definition inside its isolated scope.
        /// </summary>
        private string RenderDefinition(CallNode call, RenderContext caller)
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
        private IReadOnlyDictionary<string, object?> CreateCallContext(
            DefinitionNode definition,
            IReadOnlyList<CallArgument> arguments,
            RenderContext caller)
        {
            var argumentValues = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var argument in arguments)
            {
                argumentValues[argument.Target] = EvaluateValue(argument.SourceExpression, caller.Values);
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
                    callContext[parameter.Name] = EvaluateValue(parameter.DefaultExpression, callContext);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Definition '{definition.Name}' requires parameter '{parameter.Name}'.");
                }
            }

            return callContext;
        }

        /// <summary>
        /// Evaluates a value expression in its supplied scope.
        /// </summary>
        private object? EvaluateValue(SourceExpression source, IReadOnlyDictionary<string, object?> values)
        {
            var expression = ParseExpression(source, values, null);
            return At(source.Locate(), () => ExpressionEvaluator.Evaluate(expression));
        }

        /// <summary>
        /// Parses an expression while translating parser-relative error positions.
        /// </summary>
        private System.Linq.Expressions.Expression ParseExpression(
            SourceExpression source, IReadOnlyDictionary<string, object?> values, Type? resultType) =>
            AtExpression(source, () => new ExpressionParser(source.Text, values).Parse(resultType));

        /// <summary>
        /// Records a runtime include or call until the operation completes.
        /// </summary>
        private T WithFrame<T>(string kind, string target, SourceLocation location, Func<T> operation)
        {
            _frames.Add(new TemplateRenderFrame(kind, target, TemplateSourceLocation.From(location)));
            try
            {
                return At(location, operation);
            }
            finally
            {
                _frames.RemoveAt(_frames.Count - 1);
            }
        }

        /// <summary>
        /// Captures precise expression parse positions and the active invocation chain.
        /// </summary>
        private T AtExpression<T>(SourceExpression source, Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (Exception exception) when (ShouldWrap(exception))
            {
                var position = exception is ExpressionParseException parse ? parse.Position : 0;
                throw new TemplateRenderException(exception, source.Locate(position), _frames);
            }
        }

        /// <summary>
        /// Captures a statement-level failure without replacing a more precise nested diagnostic.
        /// </summary>
        private T At<T>(SourceLocation location, Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (Exception exception) when (ShouldWrap(exception))
            {
                throw new TemplateRenderException(exception, location, _frames);
            }
        }

        /// <summary>
        /// Leaves already wrapped, cancellation, and process-fatal failures unchanged.
        /// </summary>
        private static bool ShouldWrap(Exception exception) =>
            exception is not TemplateRenderException and not OperationCanceledException and
            not OutOfMemoryException and not StackOverflowException and not AccessViolationException;
    }
}
