using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Declares a reusable, parameterized template body and its static parameter interface.
    /// </summary>
    internal sealed class DefinitionStatementPart : StatementPart
    {
        private static readonly Regex DefinitionPattern = new Regex(
            @"^""([A-Za-z_][A-Za-z0-9_]*)""(?:\s+WITH\s+(.+))?$",
            RegexOptions.CultureInvariant);

        private static readonly Regex ParameterPattern = new Regex(
            @"^[A-Za-z_][A-Za-z0-9_]*$",
            RegexOptions.CultureInvariant);

        private readonly IReadOnlyList<DefinitionParameter> _parameters;
        private readonly IReadOnlyList<TemplatePartBase> _bodyTemplate;
        /// <summary>
        /// Gets the name used by CALL statements.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Gets the source position used when reporting duplicate definitions.
        /// </summary>
        internal int Position { get; }

        /// <summary>
        /// Parses the definition body and registers the completed declaration.
        /// </summary>
        private DefinitionStatementPart(
            string name,
            IReadOnlyList<DefinitionParameter> parameters,
            string body,
            string? baseDirectory,
            TemplateCompilation compilation,
            int position) : base("DEFINE " + name)
        {
            Name = name;
            Position = position;
            _parameters = parameters;
            _bodyTemplate = Template.ParseParts(body, baseDirectory, compilation);
            compilation.RegisterDefinition(this);
        }

        /// <summary>
        /// Parses a DEFINE block through its matching ENDDEFINE boundary.
        /// </summary>
        internal static DefinitionStatementPart Parse(
            string templateText,
            string arguments,
            string? baseDirectory,
            TemplateCompilation compilation,
            int bodyStart,
            out int endPosition)
        {
            var match = DefinitionPattern.Match(arguments);
            if (!match.Success)
                throw new TemplateParseException(
                    "DEFINE statement must have the form 'DEFINE \"name\" [WITH parameter [, parameter = default]]'",
                    bodyStart);

            var parameters = ParseParameters(match.Groups[2].Success ? match.Groups[2].Value : string.Empty, bodyStart);
            var body = new StringBuilder();
            var depth = 1;
            var expectedEnds = new Stack<string>();
            expectedEnds.Push("ENDDEFINE");
            var segmentStart = bodyStart;

            while (segmentStart < templateText.Length)
            {
                var scannedStatement = ScanNextStatement(templateText, segmentStart, bodyStart, "ENDDEFINE expected");
                var statementStart = scannedStatement.Start;
                var statementEnd = scannedStatement.End;
                var nestedStatement = scannedStatement.Text;
                var statementLength = statementEnd - statementStart + 2;

                body.Append(templateText, segmentStart, statementStart - segmentStart);
                if (IsBlockStart(nestedStatement))
                {
                    body.Append(templateText, statementStart, statementLength);
                    expectedEnds.Push(ExpectedBlockEnd(nestedStatement));
                    depth++;
                }
                else if (IsStatement(nestedStatement, "ENDDEFINE", out var endArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endArgument))
                        throw new TemplateParseException("ENDDEFINE does not accept arguments", statementStart);

                    if (depth == 1)
                    {
                        endPosition = statementEnd + 2;
                        return new DefinitionStatementPart(
                            match.Groups[1].Value,
                            parameters,
                            body.ToString(),
                            baseDirectory,
                            compilation,
                            bodyStart);
                    }

                    body.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else if (IsBlockEnd(nestedStatement, out var endBlockArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endBlockArgument))
                        throw new TemplateParseException("Block end statement does not accept arguments", statementStart);
                    if (depth == 1)
                        throw new TemplateParseException($"Unexpected statement '{nestedStatement}'", statementStart);

                    body.Append(templateText, statementStart, statementLength);
                    depth--;
                }
                else if (IsNonBlockStatement(nestedStatement))
                {
                    body.Append(templateText, statementStart, statementLength);
                }
                else if (depth == 1)
                {
                    throw new TemplateParseException($"Unexpected statement '{nestedStatement}' in DEFINE block", statementStart);
                }
                else
                {
                    body.Append(templateText, statementStart, statementLength);
                }

                segmentStart = statementEnd + 2;
            }

            throw new TemplateParseException("ENDDEFINE expected", bodyStart);
        }

        /// <summary>
        /// Emits no content because definitions are invoked explicitly by CALL.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context) => string.Empty;

        /// <summary>
        /// Gets calls nested inside the definition for dependency graph validation.
        /// </summary>
        internal override IEnumerable<CallStatementPart> DefinitionCalls =>
            _bodyTemplate.SelectMany(part => part.DefinitionCalls);

        /// <summary>
        /// Gets files referenced by constructs inside the definition body.
        /// </summary>
        internal override IEnumerable<string> IncludedFiles =>
            _bodyTemplate.SelectMany(part => part.IncludedFiles);

        /// <summary>
        /// Evaluates explicit arguments and defaults into an isolated formal-parameter context.
        /// </summary>
        internal IReadOnlyDictionary<string, object?> CreateCallContext(
            IReadOnlyDictionary<string, object?>? callerContext,
            IReadOnlyList<CallArgument> arguments)
        {
            var argumentValues = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var argument in arguments)
            {
                var parser = new ExpressionParser(argument.SourceExpression, callerContext);
                argumentValues[argument.Target] = ExpressionEvaluator.Evaluate(parser.Parse(null));
            }

            var callContext = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var parameter in _parameters)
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
                        $"Definition '{Name}' requires parameter '{parameter.Name}'.");
                }
            }

            return callContext;
        }

        /// <summary>
        /// Renders the definition body with the values supplied by a validated call.
        /// </summary>
        internal string RenderCall(
            IReadOnlyDictionary<string, object?>? callerContext,
            IReadOnlyList<CallArgument> arguments)
        {
            var callContext = CreateCallContext(callerContext, arguments);
            return Template.RenderParts(_bodyTemplate, callContext);
        }

        /// <summary>
        /// Gets every declared parameter target.
        /// </summary>
        internal IReadOnlyCollection<string> ParameterNames =>
            _parameters.Select(parameter => parameter.Name).ToArray();

        /// <summary>
        /// Gets parameters that callers must provide because they have no default.
        /// </summary>
        internal IReadOnlyCollection<string> RequiredParameterNames =>
            _parameters.Where(parameter => parameter.DefaultExpression == null)
                .Select(parameter => parameter.Name)
                .ToArray();

        /// <summary>
        /// Parses required and optional formal parameters while enforcing declaration order.
        /// </summary>
        private static IReadOnlyList<DefinitionParameter> ParseParameters(string arguments, int position)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return Array.Empty<DefinitionParameter>();

            var parameters = new List<DefinitionParameter>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var optionalSeen = false;
            foreach (var argument in SplitArguments(arguments, position, "DEFINE"))
            {
                var equalsIndex = FindTopLevelDefaultSeparator(argument);
                var name = (equalsIndex < 0 ? argument : argument[..equalsIndex]).Trim();
                var defaultExpression = equalsIndex < 0 ? null : argument[(equalsIndex + 1)..].Trim();
                if (!ParameterPattern.IsMatch(name))
                    throw new TemplateParseException(
                        "DEFINE parameters must be identifiers with optional default expressions",
                        position);
                if (!names.Add(name))
                    throw new TemplateParseException($"DEFINE parameter '{name}' is specified more than once", position);
                if (equalsIndex >= 0 && string.IsNullOrWhiteSpace(defaultExpression))
                    throw new TemplateParseException($"DEFINE default for parameter '{name}' cannot be empty", position);
                if (defaultExpression == null)
                {
                    if (optionalSeen)
                        throw new TemplateParseException("DEFINE required parameters cannot follow parameters with defaults", position);
                }
                else
                {
                    optionalSeen = true;
                }

                parameters.Add(new DefinitionParameter(name, defaultExpression));
            }

            return parameters;
        }

        /// <summary>
        /// Finds the first assignment separator outside nested expressions and quoted values.
        /// </summary>
        private static int FindTopLevelDefaultSeparator(string text)
        {
            var quote = '\0';
            var depth = 0;
            var escaped = false;
            for (var index = 0; index < text.Length; index++)
            {
                var character = text[index];
                if (quote != '\0')
                {
                    if (escaped)
                        escaped = false;
                    else if (character == '\\')
                        escaped = true;
                    else if (character == quote)
                        quote = '\0';
                    continue;
                }

                if (character is '"' or '\'')
                {
                    quote = character;
                }
                else if (character is '(' or '[')
                {
                    depth++;
                }
                else if (character is ')' or ']')
                {
                    depth--;
                }
                else if (character == '=' && depth == 0 &&
                    (index == 0 || text[index - 1] is not '=' and not '!' and not '<' and not '>') &&
                    (index + 1 >= text.Length || text[index + 1] != '='))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        /// Stores one formal parameter and its optional default evaluated in the isolated call-parameter context.
        /// </summary>
        private sealed record DefinitionParameter(string Name, string? DefaultExpression);
    }
}
