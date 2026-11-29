using RTemplates.Core.Compilation;
using RTemplates.Core.Lexing;
using RTemplates.Core.Syntax;
using RTemplates.Dynamic;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RTemplates.Core.Parsing
{
    /// <summary>
    /// Recursively converts located lexer tokens into a typed template syntax tree.
    /// </summary>
    internal sealed class TemplateParser
    {
        private static readonly Regex ForPattern = new(
            @"^([A-Za-z_][A-Za-z0-9_]*)\s+IN\s+(.+)$",
            RegexOptions.CultureInvariant);

        private static readonly Regex DefinitionPattern = new(
            @"^""([A-Za-z_][A-Za-z0-9_]*)""(?:\s+WITH\s+(.+))?$",
            RegexOptions.CultureInvariant);

        private static readonly Regex CallPattern = new(
            @"^""([A-Za-z_][A-Za-z0-9_]*)""(?:\s+WITH\s+(.+))?$",
            RegexOptions.CultureInvariant);

        private static readonly Regex IdentifierPattern = new(
            @"^[A-Za-z_][A-Za-z0-9_]*$",
            RegexOptions.CultureInvariant);

        private static readonly Regex VariableMappingPattern = new(
            @"^([A-Za-z_][A-Za-z0-9_]*)(?:\s+AS\s+([A-Za-z_][A-Za-z0-9_]*))?$",
            RegexOptions.CultureInvariant);

        private static readonly string[] BlockBoundaries =
        {
            "ELSEIF", "ELSE", "ENDIF", "ENDFOR", "ENDFOREACH", "ENDDEFINE"
        };

        private readonly IReadOnlyList<TemplateToken> _tokens;
        private readonly TemplateCompilation _compilation;
        private int _index;

        /// <summary>
        /// Initializes a recursive parser for one lexed source and compilation graph.
        /// </summary>
        internal TemplateParser(
            IReadOnlyList<TemplateToken> tokens,
            TemplateCompilation compilation)
        {
            _tokens = tokens;
            _compilation = compilation;
        }

        /// <summary>
        /// Parses all tokens from the current source into one typed document.
        /// </summary>
        internal TemplateDocument Parse()
        {
            var document = ParseSequence(Array.Empty<string>(), null);
            if (_index != _tokens.Count)
                throw new TemplateParseException("Unexpected template content", _tokens[_index].Location);
            return document;
        }

        /// <summary>
        /// Parses a source sequence until one of the supplied same-level statement boundaries.
        /// </summary>
        private TemplateDocument ParseSequence(IReadOnlyCollection<string> terminators, string? blockName)
        {
            var nodes = new List<TemplateNode>();
            while (_index < _tokens.Count)
            {
                var token = _tokens[_index];
                if (token.Kind == TemplateTokenKind.Text)
                {
                    nodes.Add(new TextNode(token.Text, token.Location));
                    _index++;
                    continue;
                }

                if (token.Kind == TemplateTokenKind.Expression)
                {
                    nodes.Add(new ExpressionNode(
                        new SourceExpression(token.Text, token.Source, token.Location.Offset + 2),
                        token.Location));
                    _index++;
                    continue;
                }

                if (token.Kind == TemplateTokenKind.Comment)
                {
                    nodes.Add(new CommentNode(token.Location));
                    _index++;
                    continue;
                }

                var statement = token.Text.Trim();
                if (terminators.Any(name => IsStatement(statement, name, out _)))
                    return new TemplateDocument(nodes);

                if (BlockBoundaries.Any(name => IsStatement(statement, name, out _)))
                {
                    var message = blockName == null
                        ? $"Unexpected statement '{statement}'"
                        : $"Unexpected statement '{statement}' in {blockName} block";
                    throw new TemplateParseException(message, token.Location);
                }

                nodes.Add(ParseStatement());
            }

            return new TemplateDocument(nodes);
        }

        /// <summary>
        /// Dispatches one opening or leaf statement to its typed parser.
        /// </summary>
        private TemplateNode ParseStatement()
        {
            var token = _tokens[_index++];
            var statement = token.Text.Trim();

            if (IsStatement(statement, "IF", out var condition))
                return ParseIf(condition, token);
            if (IsStatement(statement, "FOR", out var forArguments))
                return ParseFor(forArguments, token);
            if (IsStatement(statement, "FOREACH", out var foreachArguments))
                return ParseForEach(foreachArguments, token);
            if (IsStatement(statement, "INCLUDE", out var includeArguments))
                return ParseInclude(includeArguments, token);
            if (IsStatement(statement, "IMPORT", out var importArguments))
                return ParseImport(importArguments, token);
            if (IsStatement(statement, "DEFINE", out var definitionArguments))
                return ParseDefinition(definitionArguments, token);
            if (IsStatement(statement, "CALL", out var callArguments))
                return ParseCall(callArguments, token);
            if (IsStatement(statement, "EMIT", out var emitArguments))
                return ParseEmit(emitArguments, token);

            throw new TemplateParseException($"Unknown statement '{statement}'", token.Location);
        }

        /// <summary>
        /// Parses the fixed EMIT prefix without interpreting the remaining expression.
        /// </summary>
        private static TemplateNode ParseEmit(string arguments, TemplateToken token)
        {
            var remaining = arguments.TrimStart();
            var encoding = EmitEncoding.None;
            if (IsStatement(remaining, "HTML", out var afterHtml))
            {
                encoding = EmitEncoding.Html;
                remaining = afterHtml;
            }
            else if (IsStatement(remaining, "MARKDOWN", out var afterMarkdown))
            {
                encoding = EmitEncoding.Markdown;
                remaining = afterMarkdown;
            }

            string? format = null;
            if (IsStatement(remaining, "FORMAT", out var afterFormat))
            {
                if (afterFormat.Length == 0 || afterFormat[0] != '"')
                    throw new TemplateParseException("EMIT FORMAT requires a double-quoted format string", token.Location);

                var escaped = false;
                var end = -1;
                for (var index = 1; index < afterFormat.Length; index++)
                {
                    if (escaped)
                        escaped = false;
                    else if (afterFormat[index] == '\\')
                        escaped = true;
                    else if (afterFormat[index] == '"')
                    {
                        end = index;
                        break;
                    }
                }

                if (end < 0 || (end + 1 < afterFormat.Length && !char.IsWhiteSpace(afterFormat[end + 1])))
                    throw new TemplateParseException("EMIT FORMAT requires a complete double-quoted format string", token.Location);
                try
                {
                    format = StringParser.ParseStringAndUnescape(afterFormat[..(end + 1)], token.Location.Offset);
                }
                catch (ExpressionParseException ex)
                {
                    throw new TemplateParseException("Invalid EMIT format string", token.Location, ex);
                }
                remaining = afterFormat[(end + 1)..].TrimStart();
            }

            if ((encoding == EmitEncoding.None && format == null) ||
                !IsStatement(remaining, "VALUE", out var expression) ||
                string.IsNullOrWhiteSpace(expression))
            {
                throw new TemplateParseException(
                    "EMIT requires an output mode or FORMAT followed by VALUE and an expression",
                    token.Location);
            }

            var source = new SourceExpression(
                expression, token.Source, ArgumentOffset(token, "EMIT") + arguments.Length - expression.Length);
            return new EmitNode(source, encoding, format, token.Location);
        }

        /// <summary>
        /// Parses IF, ELSEIF, ELSE, and ENDIF branches with recursively nested bodies.
        /// </summary>
        private TemplateNode ParseIf(string condition, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            if (string.IsNullOrWhiteSpace(condition))
                throw new TemplateParseException("IF statement requires a condition", position);

            var firstBody = ParseSequence(new[] { "ELSEIF", "ELSE", "ENDIF" }, "IF");
            var branches = new List<ConditionalBranch>();
            while (_index < _tokens.Count)
            {
                var token = _tokens[_index];
                if (IsStatement(token.Text.Trim(), "ELSEIF", out var elseIfCondition))
                {
                    if (string.IsNullOrWhiteSpace(elseIfCondition))
                        throw new TemplateParseException("ELSEIF statement requires a condition", token.Location);
                    _index++;
                    branches.Add(new ConditionalBranch(
                        new SourceExpression(elseIfCondition, token.Source, ArgumentOffset(token, "ELSEIF")),
                        ParseSequence(new[] { "ELSEIF", "ELSE", "ENDIF" }, "IF")));
                    continue;
                }

                break;
            }

            TemplateDocument? elseBody = null;
            if (_index < _tokens.Count && IsStatement(_tokens[_index].Text.Trim(), "ELSE", out var elseArgument))
            {
                var elseToken = _tokens[_index++];
                if (!string.IsNullOrWhiteSpace(elseArgument))
                    throw new TemplateParseException("ELSE does not accept arguments", elseToken.Location);
                elseBody = ParseSequence(new[] { "ENDIF" }, "IF");
            }

            ConsumeEnd("ENDIF", position);
            return new IfNode(
                new ConditionalBranch(new SourceExpression(condition, opening.Source, ArgumentOffset(opening, "IF")), firstBody),
                branches,
                elseBody,
                opening.Location);
        }

        /// <summary>
        /// Parses a bounded integer repetition statement and its matching ENDFOR.
        /// </summary>
        private TemplateNode ParseFor(string arguments, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            var match = ForPattern.Match(arguments);
            if (!match.Success)
            {
                throw new TemplateParseException(
                    "FOR statement must have the form 'FOR variable IN upperBound'",
                    position);
            }

            var body = ParseSequence(new[] { "ENDFOR" }, "FOR");
            ConsumeEnd("ENDFOR", position);
            return new ForNode(
                match.Groups[1].Value,
                ExpressionFromGroup(match.Groups[2], opening, ArgumentOffset(opening, "FOR")),
                body,
                opening.Location);
        }

        /// <summary>
        /// Parses an array iteration statement and its matching ENDFOREACH.
        /// </summary>
        private TemplateNode ParseForEach(string arguments, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            var match = ForPattern.Match(arguments);
            if (!match.Success)
            {
                throw new TemplateParseException(
                    "FOREACH statement must have the form 'FOREACH variable IN collectionExpression [INDEX indexVariable]'",
                    position);
            }

            var variable = match.Groups[1].Value;
            var source = match.Groups[2].Value.Trim();
            var separator = FindForEachIndexClause(source, position);
            var collection = (separator < 0 ? source : source[..separator]).Trim();
            var index = separator < 0 ? "index" : source[(separator + 5)..].Trim();
            if (collection.Length == 0 || !IdentifierPattern.IsMatch(index))
            {
                throw new TemplateParseException(
                    "FOREACH requires a collection expression and an identifier after INDEX",
                    position);
            }
            if (variable == index)
            {
                throw new TemplateParseException(
                    "FOREACH iteration and index variables must have different names",
                    position);
            }

            var body = ParseSequence(new[] { "ENDFOREACH" }, "FOREACH");
            ConsumeEnd("ENDFOREACH", position);
            var rawCollection = match.Groups[2].Value;
            var leading = rawCollection.Length - rawCollection.TrimStart().Length;
            var collectionSource = new SourceExpression(collection, opening.Source,
                ArgumentOffset(opening, "FOREACH") + match.Groups[2].Index + leading);
            return new ForEachNode(variable, collectionSource, IdentifierPattern.IsMatch(collection), index, body, opening.Location);
        }

        /// <summary>
        /// Finds a top-level INDEX clause without splitting nested or quoted expressions.
        /// </summary>
        private static int FindForEachIndexClause(string source, int position)
        {
            var brackets = new Stack<char>();
            var quote = '\0';
            var escaped = false;
            var separator = -1;
            for (var i = 0; i < source.Length; i++)
            {
                var character = source[i];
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
                    quote = character;
                else if (character is '(' or '[')
                    brackets.Push(character);
                else if (character is ')' or ']')
                {
                    if (brackets.Count == 0 || brackets.Pop() != (character == ')' ? '(' : '['))
                        throw new TemplateParseException("FOREACH expression has unmatched brackets", position);
                }
                else if (separator < 0 && brackets.Count == 0 && i > 0 && char.IsWhiteSpace(source[i - 1]) &&
                    source.AsSpan(i).StartsWith("INDEX".AsSpan(), StringComparison.Ordinal) &&
                    (i + 5 == source.Length || char.IsWhiteSpace(source[i + 5])))
                {
                    var previous = i - 1;
                    while (previous >= 0 && char.IsWhiteSpace(source[previous]))
                        previous--;
                    if (previous >= 0 && (char.IsLetterOrDigit(source[previous]) ||
                        source[previous] is '_' or ')' or ']' or '"' or '\''))
                    {
                        separator = i;
                    }
                }
            }

            if (quote != '\0' || brackets.Count != 0)
                throw new TemplateParseException("FOREACH expression has an unterminated quote or bracket", position);
            return separator;
        }

        /// <summary>
        /// Parses and compiles a relative INCLUDE statement with optional context projections.
        /// </summary>
        private TemplateNode ParseInclude(string arguments, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            var pathEnd = arguments.IndexOf('"', 1);
            if (arguments.Length < 2 || arguments[0] != '"' || pathEnd < 1)
                throw new TemplateParseException("INCLUDE statement requires a quoted template path", position);

            var templatePath = arguments[1..pathEnd];
            if (string.IsNullOrWhiteSpace(templatePath))
                throw new TemplateParseException("INCLUDE template path cannot be empty", position);

            var remaining = arguments[(pathEnd + 1)..].Trim();
            IReadOnlyList<VariableMapping>? mappings = null;
            if (remaining.Length > 0)
            {
                if (!remaining.StartsWith("WITH ", StringComparison.Ordinal))
                {
                    throw new TemplateParseException(
                        "INCLUDE accepts only an optional WITH variable list after the template path",
                        position);
                }

                var remainingStart = pathEnd + 1;
                while (remainingStart < arguments.Length && char.IsWhiteSpace(arguments[remainingStart]))
                    remainingStart++;
                mappings = ParseVariableMappings(
                    remaining[5..], position, opening, ArgumentOffset(opening, "INCLUDE") + remainingStart + 5);
            }

            var baseDirectory = GetBaseDirectory(opening);
            if (string.IsNullOrEmpty(baseDirectory))
            {
                throw new InvalidOperationException(
                    "INCLUDE statements require a file-based template with a base directory.");
            }

            var fullPath = Path.GetFullPath(Path.Combine(baseDirectory, templatePath));
            var document = _compilation.CompileIncludeFile(fullPath);
            return new IncludeNode(fullPath, document, mappings, opening.Location);
        }

        /// <summary>
        /// Parses and compiles an IMPORT statement as a definition-only library.
        /// </summary>
        private TemplateNode ParseImport(string arguments, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            var path = ParseQuotedPath(arguments, "IMPORT", position);
            var baseDirectory = GetBaseDirectory(opening);
            if (string.IsNullOrEmpty(baseDirectory))
                throw new InvalidOperationException("IMPORT statements require a file-based template with a base directory.");

            var fullPath = Path.GetFullPath(Path.Combine(baseDirectory, path));
            _compilation.ImportDefinitionFile(fullPath, position);
            return new ImportNode(fullPath, opening.Location);
        }

        /// <summary>
        /// Parses a DEFINE declaration, registers it, and locates its matching ENDDEFINE.
        /// </summary>
        private TemplateNode ParseDefinition(string arguments, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            var match = DefinitionPattern.Match(arguments);
            if (!match.Success)
            {
                throw new TemplateParseException(
                    "DEFINE statement must have the form 'DEFINE \"name\" [WITH parameter [, parameter = default]]'",
                    position);
            }

            var parameters = ParseParameters(
                match.Groups[2].Success ? match.Groups[2].Value : string.Empty,
                position, opening, ArgumentOffset(opening, "DEFINE") + match.Groups[2].Index);
            var body = ParseSequence(new[] { "ENDDEFINE" }, "DEFINE");
            ConsumeEnd("ENDDEFINE", position);
            var node = new DefinitionNode(
                match.Groups[1].Value,
                parameters,
                body,
                opening.Location);
            _compilation.RegisterDefinition(node);
            return node;
        }

        /// <summary>
        /// Parses a CALL declaration and its expression-to-parameter mappings.
        /// </summary>
        private TemplateNode ParseCall(string arguments, TemplateToken opening)
        {
            var position = StatementEnd(opening);
            var match = CallPattern.Match(arguments);
            if (!match.Success)
            {
                throw new TemplateParseException(
                    "CALL statement must have the form 'CALL \"name\" [WITH expression [AS parameter]]'",
                    position);
            }

            var parsedArguments = ParseCallArguments(
                match.Groups[2].Success ? match.Groups[2].Value : string.Empty,
                position, opening, ArgumentOffset(opening, "CALL") + match.Groups[2].Index);
            return new CallNode(match.Groups[1].Value, parsedArguments, opening.Location);
        }

        /// <summary>
        /// Consumes and validates one matching block-end statement.
        /// </summary>
        private void ConsumeEnd(string expected, int missingPosition)
        {
            if (_index >= _tokens.Count)
                throw new TemplateParseException($"{expected} expected", missingPosition);

            var token = _tokens[_index++];
            if (!IsStatement(token.Text.Trim(), expected, out var argument))
                throw new TemplateParseException($"Expected '{expected}' but found '{token.Text.Trim()}'", token.Location);
            if (!string.IsNullOrWhiteSpace(argument))
                throw new TemplateParseException($"{expected} does not accept arguments", token.Location);
        }

        /// <summary>
        /// Parses a comma-separated INCLUDE WITH variable projection.
        /// </summary>
        private static IReadOnlyList<VariableMapping> ParseVariableMappings(
            string mappings, int position, TemplateToken token, int offset)
        {
            if (string.IsNullOrWhiteSpace(mappings))
                throw new TemplateParseException("INCLUDE WITH requires at least one variable", position);

            var parsed = new List<VariableMapping>();
            var targets = new HashSet<string>(StringComparer.Ordinal);
            var mappingOffset = 0;
            foreach (var mapping in mappings.Split(','))
            {
                var match = VariableMappingPattern.Match(mapping.Trim());
                if (!match.Success)
                {
                    throw new TemplateParseException(
                        "INCLUDE variable mappings must have the form 'variable [AS newName]'",
                        position);
                }

                var source = match.Groups[1].Value;
                var target = match.Groups[2].Success ? match.Groups[2].Value : source;
                if (!targets.Add(target))
                    throw new TemplateParseException($"INCLUDE target variable '{target}' is specified more than once", position);
                var leading = mapping.Length - mapping.TrimStart().Length;
                parsed.Add(new VariableMapping(source, target, token.Source.Locate(offset + mappingOffset + leading)));
                mappingOffset += mapping.Length + 1;
            }

            return parsed;
        }

        /// <summary>
        /// Parses ordered required and optional formal definition parameters.
        /// </summary>
        private static IReadOnlyList<DefinitionParameter> ParseParameters(
            string arguments, int position, TemplateToken token, int offset)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return Array.Empty<DefinitionParameter>();

            var parameters = new List<DefinitionParameter>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var optionalSeen = false;
            foreach (var part in SplitArguments(arguments, position, "DEFINE"))
            {
                var argument = part.Text;
                var equalsIndex = FindTopLevelDefaultSeparator(argument);
                var name = (equalsIndex < 0 ? argument : argument[..equalsIndex]).Trim();
                var defaultExpression = equalsIndex < 0 ? null : argument[(equalsIndex + 1)..].Trim();
                if (!IdentifierPattern.IsMatch(name))
                {
                    throw new TemplateParseException(
                        "DEFINE parameters must be identifiers with optional default expressions",
                        position);
                }
                if (!names.Add(name))
                    throw new TemplateParseException($"DEFINE parameter '{name}' is specified more than once", position);
                if (equalsIndex >= 0 && string.IsNullOrWhiteSpace(defaultExpression))
                    throw new TemplateParseException($"DEFINE default for parameter '{name}' cannot be empty", position);
                if (defaultExpression == null)
                {
                    if (optionalSeen)
                    {
                        throw new TemplateParseException(
                            "DEFINE required parameters cannot follow parameters with defaults",
                            position);
                    }
                }
                else
                {
                    optionalSeen = true;
                }

                SourceExpression? defaultSource = null;
                if (defaultExpression != null)
                {
                    var rawDefault = argument[(equalsIndex + 1)..];
                    var leading = rawDefault.Length - rawDefault.TrimStart().Length;
                    defaultSource = new SourceExpression(defaultExpression, token.Source,
                        offset + part.Offset + equalsIndex + 1 + leading);
                }
                parameters.Add(new DefinitionParameter(name, defaultSource));
            }

            return parameters;
        }

        /// <summary>
        /// Parses CALL WITH expression mappings with optional explicit target aliases.
        /// </summary>
        private static IReadOnlyList<CallArgument> ParseCallArguments(
            string arguments, int position, TemplateToken token, int offset)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return Array.Empty<CallArgument>();

            var parsed = new List<CallArgument>();
            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var part in SplitArguments(arguments, position, "CALL"))
            {
                var mapping = part.Text;
                var asIndex = FindTopLevelAlias(mapping);
                var source = (asIndex < 0 ? mapping : mapping[..asIndex]).Trim();
                var target = asIndex < 0 ? source : mapping[(asIndex + 4)..].Trim();
                if (string.IsNullOrWhiteSpace(source))
                    throw new TemplateParseException("CALL argument source expression cannot be empty", position);
                if (asIndex < 0 && !IdentifierPattern.IsMatch(target))
                {
                    throw new TemplateParseException(
                        "CALL expressions require 'AS parameter'; unaliased arguments must be identifiers",
                        position);
                }
                if (!IdentifierPattern.IsMatch(target))
                    throw new TemplateParseException($"CALL target '{target}' is not a valid parameter name", position);
                if (!targets.Add(target))
                    throw new TemplateParseException($"CALL target parameter '{target}' is specified more than once", position);
                parsed.Add(new CallArgument(new SourceExpression(source, token.Source, offset + part.Offset), target));
            }

            return parsed;
        }

        /// <summary>
        /// Splits a statement argument list on top-level commas.
        /// </summary>
        private static IReadOnlyList<ArgumentPart> SplitArguments(string arguments, int position, string statementName)
        {
            var values = new List<ArgumentPart>();
            var start = 0;
            var depth = 0;
            var quote = '\0';
            var escaped = false;
            for (var index = 0; index < arguments.Length; index++)
            {
                var character = arguments[index];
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
                    quote = character;
                else if (character is '(' or '[')
                    depth++;
                else if (character is ')' or ']')
                {
                    depth--;
                    if (depth < 0)
                        throw new TemplateParseException($"{statementName} argument list has unmatched brackets", position);
                }
                else if (character == ',' && depth == 0)
                {
                    AddArgument(arguments, start, index, position, statementName, values);
                    start = index + 1;
                }
            }

            if (quote != '\0' || depth != 0)
            {
                throw new TemplateParseException(
                    $"{statementName} argument list has an unterminated quote or bracket",
                    position);
            }

            AddArgument(arguments, start, arguments.Length, position, statementName, values);
            return values;
        }

        /// <summary>
        /// Adds one non-empty trimmed argument to a parsed list.
        /// </summary>
        private static void AddArgument(
            string text,
            int start,
            int end,
            int position,
            string statementName,
            ICollection<ArgumentPart> values)
        {
            var value = text[start..end].Trim();
            if (value.Length == 0)
                throw new TemplateParseException($"{statementName} argument list contains an empty argument", position);
            var leading = text[start..end].Length - text[start..end].TrimStart().Length;
            values.Add(new ArgumentPart(value, start + leading));
        }

        /// <summary>
        /// Stores a trimmed argument and its offset in the unsplit argument list.
        /// </summary>
        private sealed record ArgumentPart(string Text, int Offset);

        /// <summary>
        /// Locates a statement's trimmed argument in its original token.
        /// </summary>
        private static int ArgumentOffset(TemplateToken token, string keyword)
        {
            var index = 0;
            while (index < token.Text.Length && char.IsWhiteSpace(token.Text[index]))
                index++;
            index += keyword.Length;
            while (index < token.Text.Length && char.IsWhiteSpace(token.Text[index]))
                index++;
            return token.Location.Offset + 2 + index;
        }

        /// <summary>
        /// Retains the location of a trimmed regular-expression capture.
        /// </summary>
        private static SourceExpression ExpressionFromGroup(Group group, TemplateToken token, int argumentOffset)
        {
            var value = group.Value;
            var leading = value.Length - value.TrimStart().Length;
            return new SourceExpression(value.Trim(), token.Source, argumentOffset + group.Index + leading);
        }

        /// <summary>
        /// Locates a formal-parameter default separator outside nested expressions.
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
                    quote = character;
                else if (character is '(' or '[')
                    depth++;
                else if (character is ')' or ']')
                    depth--;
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
        /// Locates an uppercase AS separator outside quoted or nested expression content.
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
                    quote = character;
                else if (character is '(' or '[')
                    depth++;
                else if (character is ')' or ']')
                    depth--;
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

        /// <summary>
        /// Extracts a sole double-quoted path argument.
        /// </summary>
        private static string ParseQuotedPath(string arguments, string statementName, int position)
        {
            var pathEnd = arguments.IndexOf('"', 1);
            if (arguments.Length < 2 || arguments[0] != '"' || pathEnd < 1)
                throw new TemplateParseException($"{statementName} statement requires a quoted template path", position);
            if (!string.IsNullOrWhiteSpace(arguments[(pathEnd + 1)..]))
                throw new TemplateParseException($"{statementName} accepts only a quoted template path", position);

            var path = arguments[1..pathEnd];
            if (string.IsNullOrWhiteSpace(path))
                throw new TemplateParseException($"{statementName} template path cannot be empty", position);
            return path;
        }

        /// <summary>
        /// Resolves the directory used for relative statements from the current source token.
        /// </summary>
        private static string? GetBaseDirectory(TemplateToken token)
        {
            var sourcePath = token.Location.SourcePath;
            return sourcePath == null ? null : Path.GetDirectoryName(sourcePath);
        }

        /// <summary>
        /// Gets the first source offset after a statement's closing delimiter.
        /// </summary>
        private static int StatementEnd(TemplateToken token) =>
            token.Location.Offset + token.Location.Length;

        /// <summary>
        /// Determines whether a normalized statement starts with an exact case-sensitive keyword.
        /// </summary>
        private static bool IsStatement(string statement, string name, out string argument)
        {
            argument = string.Empty;
            if (statement.Length < name.Length ||
                !statement.StartsWith(name, StringComparison.Ordinal))
                return false;
            if (statement.Length > name.Length &&
                !char.IsWhiteSpace(statement[name.Length]))
                return false;

            argument = statement.Length == name.Length
                ? string.Empty
                : statement[name.Length..].Trim();
            return true;
        }
    }
}
