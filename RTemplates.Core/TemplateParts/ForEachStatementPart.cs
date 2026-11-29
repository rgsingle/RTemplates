using RTemplates.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RTemplates.Core.TemplateParts
{
    /// <summary>
    /// Repeats a parsed body for each element of an array context variable.
    /// </summary>
    internal class ForEachStatementPart : StatementPart
    {
        private static readonly Regex ForEachArgumentsPattern = new Regex(
            @"^([A-Za-z_][A-Za-z0-9_]*)\s+IN\s+([A-Za-z_][A-Za-z0-9_]*)(?:\s+INDEX\s+([A-Za-z_][A-Za-z0-9_]*))?$",
            RegexOptions.CultureInvariant);

        private readonly string _iterationVariable;
        private readonly string _collectionVariable;
        private readonly string _indexVariable;
        private readonly IReadOnlyList<TemplatePartBase> _bodyTemplate;

        /// <summary>
        /// Parses the repeated body and captures its item and index variable names.
        /// </summary>
        private ForEachStatementPart(
            string iterationVariable,
            string collectionVariable,
            string indexVariable,
            string body,
            string? baseDirectory,
            TemplateCompilation compilation) : base(
            "FOREACH " + iterationVariable + " IN " + collectionVariable)
        {
            _iterationVariable = iterationVariable;
            _collectionVariable = collectionVariable;
            _indexVariable = indexVariable;
            _bodyTemplate = Template.ParseParts(body, baseDirectory, compilation);
        }

        /// <summary>
        /// Parses a FOREACH declaration and locates its matching ENDFOREACH boundary.
        /// </summary>
        internal static ForEachStatementPart Parse(
            string templateText,
            string arguments,
            string? baseDirectory,
            TemplateCompilation compilation,
            int bodyStart,
            out int endPosition)
        {
            var match = ForEachArgumentsPattern.Match(arguments);
            if (!match.Success)
                throw new TemplateParseException("FOREACH statement must have the form 'FOREACH variable IN arrayVariable [INDEX indexVariable]'", bodyStart);

            var iterationVariable = match.Groups[1].Value;
            var collectionVariable = match.Groups[2].Value;
            var indexVariable = match.Groups[3].Success ? match.Groups[3].Value : "index";
            if (iterationVariable == indexVariable)
                throw new TemplateParseException("FOREACH iteration and index variables must have different names", bodyStart);

            var body = new StringBuilder();
            var depth = 1;
            var expectedEnds = new Stack<string>();
            expectedEnds.Push("ENDFOREACH");
            var segmentStart = bodyStart;

            while (segmentStart < templateText.Length)
            {
                var scannedStatement = ScanNextStatement(templateText, segmentStart, bodyStart, "ENDFOREACH expected");
                var statementStart = scannedStatement.Start;
                var statementEnd = scannedStatement.End;
                var nestedStatement = scannedStatement.Text;

                body.Append(templateText, segmentStart, statementStart - segmentStart);
                var statementLength = statementEnd - statementStart + 2;

                if (IsBlockStart(nestedStatement))
                {
                    body.Append(templateText, statementStart, statementLength);
                    expectedEnds.Push(ExpectedBlockEnd(nestedStatement));
                    depth++;
                }
                else if (IsStatement(nestedStatement, "ENDFOREACH", out var endForeachArgument))
                {
                    EnsureMatchingBlockEnd(expectedEnds, nestedStatement, statementStart);
                    if (!string.IsNullOrWhiteSpace(endForeachArgument))
                        throw new TemplateParseException("ENDFOREACH does not accept arguments", statementStart);

                    if (depth == 1)
                    {
                        endPosition = statementEnd + 2;
                        return new ForEachStatementPart(
                            iterationVariable,
                            collectionVariable,
                            indexVariable,
                            body.ToString(),
                            baseDirectory,
                            compilation);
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
                else
                {
                    if (depth == 1)
                        throw new TemplateParseException($"Unexpected statement '{nestedStatement}' in FOREACH block", statementStart);

                    body.Append(templateText, statementStart, statementLength);
                }

                segmentStart = statementEnd + 2;
            }

            throw new TemplateParseException("ENDFOREACH expected", bodyStart);
        }

        /// <summary>
        /// Renders the body once per array element without mutating the caller context.
        /// </summary>
        internal override string Render(IReadOnlyDictionary<string, object?>? context)
        {
            if (context == null || !context.TryGetValue(_collectionVariable, out var collection))
                throw new KeyNotFoundException($"FOREACH collection variable '{_collectionVariable}' was not provided.");

            if (collection is not Array array)
                throw new InvalidOperationException($"FOREACH variable '{_collectionVariable}' must contain an array.");

            var rendered = new StringBuilder();
            var iterationContext = new Dictionary<string, object?>(context);
            var index = 0;

            foreach (var item in array)
            {
                iterationContext[_iterationVariable] = item;
                iterationContext[_indexVariable] = index++;
                rendered.Append(Template.RenderParts(_bodyTemplate, iterationContext));
            }

            return rendered.ToString();
        }

        /// <summary>
        /// Aggregates source dependencies referenced inside the iteration body.
        /// </summary>
        internal override IEnumerable<string> IncludedFiles
        {
            get
            {
                foreach (var part in _bodyTemplate)
                {
                    foreach (var includedFile in part.IncludedFiles)
                        yield return includedFile;
                }
            }
        }

        /// <summary>
        /// Exposes definition calls nested in the iteration body.
        /// </summary>
        internal override IEnumerable<CallStatementPart> DefinitionCalls =>
            _bodyTemplate.SelectMany(part => part.DefinitionCalls);
    }
}
