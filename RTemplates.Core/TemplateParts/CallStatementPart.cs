using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Invokes a compiled procedure definition with explicitly mapped caller expressions.
    /// </summary>
    internal sealed class CallStatementPart : StatementPart
    {
        private static readonly Regex CallPattern = new Regex(
            @"^""([A-Za-z_][A-Za-z0-9_]*)""(?:\s+WITH\s+(.+))?$",
            RegexOptions.CultureInvariant);

        private static readonly Regex IdentifierPattern = new Regex(
            @"^[A-Za-z_][A-Za-z0-9_]*$",
            RegexOptions.CultureInvariant);

        [ThreadStatic]
        private static HashSet<string>? _activeDefinitions;

        private readonly TemplateCompilation _compilation;
        private readonly IReadOnlyList<CallArgument> _arguments;

        /// <summary>
        /// Gets the statically resolved definition name.
        /// </summary>
        internal string DefinitionName { get; }

        /// <summary>
        /// Gets the source position used for validation errors.
        /// </summary>
        internal int Position { get; }

        /// <summary>
        /// Creates a validated call fragment attached to the current compilation graph.
        /// </summary>
        private CallStatementPart(
            string definitionName,
            IReadOnlyList<CallArgument> arguments,
            TemplateCompilation compilation,
            int position) : base("CALL " + definitionName)
        {
            DefinitionName = definitionName;
            _arguments = arguments;
            _compilation = compilation;
            Position = position;
        }

        /// <summary>
        /// Parses a CALL statement, including optional expression-to-parameter mappings.
        /// </summary>
        internal static CallStatementPart Parse(
            string arguments,
            TemplateCompilation compilation,
            int statementPosition,
            out int endPosition)
        {
            var match = CallPattern.Match(arguments);
            if (!match.Success)
                throw new TemplateParseException(
                    "CALL statement must have the form 'CALL \"name\" [WITH expression [AS parameter]]'",
                    statementPosition);

            var parsedArguments = ParseArguments(match.Groups[2].Success ? match.Groups[2].Value : string.Empty, statementPosition);
            endPosition = statementPosition;
            return new CallStatementPart(match.Groups[1].Value, parsedArguments, compilation, statementPosition);
        }

        /// <summary>
        /// Renders the referenced definition with an isolated context and guards re-entrant calls.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context)
        {
            _activeDefinitions ??= new HashSet<string>(StringComparer.Ordinal);
            if (!_activeDefinitions.Add(DefinitionName))
                throw new InvalidOperationException($"Recursive definition call '{DefinitionName}' was not allowed.");

            try
            {
                return _compilation.GetDefinition(DefinitionName, Position).RenderCall(context, _arguments);
            }
            finally
            {
                _activeDefinitions.Remove(DefinitionName);
            }
        }

        /// <summary>
        /// Exposes this call for compile-time definition existence and graph validation.
        /// </summary>
        internal override IEnumerable<CallStatementPart> DefinitionCalls
        {
            get
            {
                yield return this;
            }
        }

        /// <summary>
        /// Validates call targets and required arguments against the compiled definition interface.
        /// </summary>
        internal void ValidateArguments(DefinitionStatementPart definition)
        {
            var parameterNames = definition.ParameterNames.ToHashSet(StringComparer.Ordinal);
            foreach (var argument in _arguments)
            {
                if (!parameterNames.Contains(argument.Target))
                    throw new TemplateParseException(
                        $"CALL '{DefinitionName}' does not define parameter '{argument.Target}'",
                        Position);
            }

            var suppliedNames = _arguments.Select(argument => argument.Target).ToHashSet(StringComparer.Ordinal);
            foreach (var requiredParameter in definition.RequiredParameterNames)
            {
                if (!suppliedNames.Contains(requiredParameter))
                    throw new TemplateParseException(
                        $"CALL '{DefinitionName}' is missing required parameter '{requiredParameter}'",
                        Position);
            }
        }

        /// <summary>
        /// Splits and validates the WITH argument list, inferring targets only for identifiers.
        /// </summary>
        private static IReadOnlyList<CallArgument> ParseArguments(string arguments, int position)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return Array.Empty<CallArgument>();

            var parsed = new List<CallArgument>();
            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var mapping in SplitArguments(arguments, position, "CALL"))
            {
                var asIndex = FindTopLevelAlias(mapping);
                var source = (asIndex < 0 ? mapping : mapping[..asIndex]).Trim();
                var target = asIndex < 0 ? source : mapping[(asIndex + 4)..].Trim();
                if (string.IsNullOrWhiteSpace(source))
                    throw new TemplateParseException("CALL argument source expression cannot be empty", position);
                if (asIndex < 0 && !IdentifierPattern.IsMatch(target))
                    throw new TemplateParseException(
                        "CALL expressions require 'AS parameter'; unaliased arguments must be identifiers",
                        position);
                if (!IdentifierPattern.IsMatch(target))
                    throw new TemplateParseException($"CALL target '{target}' is not a valid parameter name", position);
                if (!targets.Add(target))
                    throw new TemplateParseException($"CALL target parameter '{target}' is specified more than once", position);

                parsed.Add(new CallArgument(source, target));
            }

            return parsed;
        }

        /// <summary>
        /// Locates an uppercase AS delimiter outside strings, parentheses, and indexers.
        /// </summary>
        private static int FindTopLevelAlias(string text)
        {
            var quote = '\0';
            var depth = 0;
            var escaped = false;
            for (var index = 0; index <= text.Length - 4; index++)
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
                else if (depth == 0 &&
                    char.IsWhiteSpace(character) &&
                    text.AsSpan(index + 1).StartsWith("AS".AsSpan(), StringComparison.Ordinal) &&
                    index + 3 < text.Length &&
                    char.IsWhiteSpace(text[index + 3]))
                {
                    return index;
                }
            }

            return -1;
        }
    }

    /// <summary>
    /// Stores one caller-side expression and the definition parameter that receives its value.
    /// </summary>
    internal sealed record CallArgument(string SourceExpression, string Target);
}
